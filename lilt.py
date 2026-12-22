"""Lilt desktop overlay for Linux and macOS. Run with --test for offline checks."""
import bisect
import hashlib
import json
import os
import re
import subprocess
import sys
import time
import unicodedata
import urllib.parse
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

MAC = sys.platform == "darwin"
LETTERS = dict(p.split(":") for p in "अ:a आ:aa इ:i ई:ee उ:u ऊ:oo ऋ:ri ए:e ऐ:ai ओ:o औ:au ऑ:aw ऍ:e ा:aa ि:i ी:ee ु:u ू:oo ृ:ri े:e ै:ai ो:o ौ:au ॉ:aw ॅ:e क:k ख:kh ग:g घ:gh ङ:ng च:ch छ:chh ज:j झ:jh ञ:ny ट:t ठ:th ड:d ढ:dh ण:n त:t थ:th द:d ध:dh न:n प:p फ:ph ब:b भ:bh म:m य:y र:r ल:l व:v श:sh ष:sh स:s ह:h ळ:l ॐ:om ः:h".split())
WORDS = dict(p.split(":") for p in "मैं:main में:mein मैंनें:maine मैंने:maine हैं:hain है:hai हूँ:hoon हूं:hoon हो:ho होठों:honthon हम:hum मुझे:mujhe मेरी:meri मेरा:mera मेरे:mere तेरा:tera तेरी:teri तेरे:tere तू:tu तुम:tum तुझसे:tujhse तुझे:tujhe ये:yeh यह:yeh वो:woh वह:woh नहीं:nahin नही:nahi भी:bhi कोई:koi कभी:kabhi क्यों:kyun क्यूँ:kyun क्या:kya यहाँ:yahaan यहां:yahaan वहाँ:wahaan कहाँ:kahaan कहां:kahaan जहाँ:jahaan कैसे:kaise जैसे:jaise लिए:liye चाहिए:chahiye हुई:hui हुआ:hua हुईं:huin हुए:hue था:tha थी:thi थीम:theme ना:na की:ki सी:si तो:to से:se जो:jo और:aur या:ya ही:hi आओ:aao आप:aap अपने:apne अपना:apna अपनी:apni तुम्हें:tumhein तुम्हारे:tumhare तुम्हारा:tumhara तुमसे:tumse तुझको:tujhko हमसे:humse हमको:humko हमनें:humne इतना:itna इतनी:itni दिल:dil प्यार:pyaar इश्क:ishq मोहब्बत:mohabbat ज़िंदगी:zindagi जिंदगी:zindagi ज़िन्दगी:zindagi जिन्दगी:zindagi दुनिया:duniya आँखों:aankhon आंखों:aankhon आँखें:aankhein आंखें:aankhein आँख:aankh साँसों:saanson सांसों:saanson रात:raat चाँद:chaand चांद:chaand हाँ:haan हां:haan राहों:raahon बातें:baatein यादें:yaadein जाने:jaane जान:jaan गया:gaya गयी:gayi गई:gayi गए:gaye आया:aaya आये:aaye आए:aaye जाए:jaaye जाये:jaaye बिना:bina साथ:saath करता:karta करती:karti करते:karte रहता:rehta रहती:rehti कहते:kehte कहना:kehna रहना:rehna रह:reh कह:keh रहे:rahe रही:rahi लगा:laga लगी:lagi अच्छा:achha अच्छी:achhi सपने:sapne अपना:apna धड़कन:dhadkan ख़ुद:khud खुद:khud खुशी:khushi ख़ुशी:khushi बस:bas फिर:phir बरसात:barsaat तेरी:teri ऐसी:aisi कैसी:kaisi हमेशा:hamesha तेरा:tera होना:hona अब:ab जब:jab तब:tab कब:kab सब:sab कर:kar पर:par".split())
VOWELS = "ािीुूृेैोौॉॅ"


def roman_word(match):
    word = unicodedata.normalize("NFC", match[0])
    if word in WORDS:
        return WORDS[word]
    out, vowel = [], False
    for i, char in enumerate(word):
        nxt = word[i+1:i+2] or " "
        if char in "़्\u200d\u200c":
            continue
        if char in "ंँ":
            out.append("m" if nxt in "पफबभम" else "n")
            continue
        part = LETTERS.get(char, char)
        if nxt == "़":
            part = dict(zip("कखगजडढफय", "q kh gh z d dh f y".split())).get(char, part)
            i += 1
            nxt = word[i+1:i+2] or " "
        out.append(part)
        if not "क" <= char <= "ह":
            vowel = True
        elif nxt not in "्" + VOWELS:
            omit = vowel and (i+1 == len(word) or
                ("क" <= nxt <= "ह" and i+2 < len(word) and word[i+2] in VOWELS))
            if not omit:
                out.append("a")
            vowel = not omit
    return "".join(out)


def roman(text):
    return re.sub(r"[ऀ-ॣ\u200d\u200c]+", roman_word, text).replace("।", ".")


STAMP = re.compile(r"\[(\d{1,5}):(\d{1,2})(?:[.:](\d{1,3}))?\]")


def parse(text):
    match = re.search(r"(?i)\[offset:\s*([+-]?\d+)\]", text)
    offset = int(match[1]) if match else 0
    rows = []
    for line in text.splitlines():
        label = re.sub(r"<\d+:\d+([.]\d+)?>", "", STAMP.sub("", line)).strip()
        for minute, sec, ms in STAMP.findall(line):
            rows.append((60*int(minute)+int(sec)+(int(ms.ljust(3,"0"))-offset)/1000, label or "♪"))
    if rows:
        return True, sorted(rows, key=lambda row: row[0])
    return False, [(0, line.strip()) for line in text.splitlines() if line.strip()]


def lookup(query):
    url = "https://lrclib.net/api/search?" + urllib.parse.urlencode({"q": query})
    req = urllib.request.Request(url, headers={"User-Agent":"Lilt/1.1 (https://github.com/akshcouldbeadev/Lilt)"})
    import ssl, certifi
    with urllib.request.urlopen(req, timeout=10, context=ssl.create_default_context(cafile=certifi.where())) as response:
        return [h for h in json.load(response) if h.get("syncedLyrics") or h.get("plainLyrics")]


def rank(h, track):
    norm = lambda x: re.sub(r"\W", "", (x or "").casefold())
    duration = track.get("duration", 0)
    delta = abs((h.get("duration") or 0)-duration) if duration else 0
    return (norm(h.get("trackName")) != norm(track.get("title")),
            norm(h.get("artistName")) != norm(track.get("artist")),
            not h.get("syncedLyrics"), delta > 2,
            bool(track.get("album")) and norm(h.get("albumName")) != norm(track["album"]), delta)


def command(*args):
    return subprocess.run(args, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                          text=True, timeout=4, check=False).stdout.strip("\n")


def linux_track(line):
    fields = line.split("\x1f")
    if len(fields) != 7 or not fields[2] or fields[1] == "Stopped":
        return None
    name, status, title, artist, album, pos, duration = fields
    return dict(source=name, title=title, artist=artist, album=album,
                playing=status=="Playing", position=float(pos)/1e6 if pos.isdigit() else None,
                duration=float(duration)/1e6 if duration.isdigit() else 0)


def media():
    if MAC:
        script = """
        function run() {
          let found = [];
          for (let name of ["Music","Spotify"]) {
            try {
              const app = Application(name);
              if (!app.running() || app.playerState() === "stopped") continue;
              const t = app.currentTrack();
              found.push({source:name,title:t.name(),artist:t.artist(),album:t.album(),
                playing:app.playerState()==="playing",position:app.playerPosition(),
                duration:t.duration()/(name==="Spotify"?1000:1)});
            } catch (e) {}
          }
          return JSON.stringify(found);
        }"""
        return json.loads(command("/usr/bin/osascript","-l","JavaScript","-e",script) or "[]")
    fmt = "\x1f".join("{{"+k+"}}" for k in
          ("playerInstance","status","title","artist","album","position","mpris:length"))
    lines = command("playerctl","-a","metadata","--format",fmt).split("\n")
    return [t for t in map(linux_track, lines) if t]


def control(name, action, seconds=None):
    if MAC:
        if name not in ("Music","Spotify"):
            return
        verb = {"previous":"previous track","next":"next track","play-pause":"playpause"}.get(action)
        if seconds is not None:
            verb = "set player position to " + str(float(seconds))
        command("/usr/bin/osascript","-e",f'tell application "{name}" to {verb}')
    else:
        command("playerctl","-p",name,action,*([str(seconds)] if seconds is not None else []))


def checks():
    assert roman("तुम ही हो, my love") == "tum hi ho, my love"
    assert parse("[offset:100]\n[00:02.5][00:01.12]Test")[1] == [(1.02,"Test"),(2.4,"Test")]
    assert not parse("Plain text")[0]
    track = linux_track("\x1f".join(["chrome.1","Playing","Song","Artist","LP","3500000","180000000"]))
    assert track["position"] == 3.5 and track["duration"] == 180
    assert rank({"duration":180},track) < rank({"duration":40},track)


if __name__ == "__main__" and "--core-test" in sys.argv:
    checks()
    print("Core tests passed")
    sys.exit()

from PySide6.QtCore import Qt, QTimer, QSettings, QPoint, QRectF
from PySide6.QtGui import QColor, QFont, QFontMetrics, QLinearGradient, QPainter, QPen
from PySide6.QtWidgets import (QApplication, QWidget, QVBoxLayout, QHBoxLayout, QPushButton,
    QLabel, QLineEdit, QComboBox, QCheckBox, QSlider, QFileDialog, QSizeGrip, QSizePolicy)


class Lyrics(QWidget):
    def __init__(self, owner):
        super().__init__()
        self.owner = owner
        self.setMinimumHeight(110)
        self.setSizePolicy(QSizePolicy.Expanding, QSizePolicy.Expanding)
        self.lines = ["", "Play a song", "Search or open a local file"]
        self.targets = []

    def paintEvent(self, event):
        painter = QPainter(self)
        step = min(self.height()/3, self.owner.fontsize.value()*1.95)
        self.targets = []
        for n, text in enumerate(self.lines):
            rect = QRectF(5, self.height()/2 + step*(n-1.5), self.width()-10, step)
            self.targets.append(rect)
            font = QFont(self.font())
            font.setWeight(QFont.Bold)
            font.setPixelSize(int(min(step*.66, self.owner.fontsize.value())))
            width = QFontMetrics(font).horizontalAdvance(text)
            if width > rect.width():
                font.setPixelSize(max(11,int(font.pixelSize()*rect.width()/width)))
            painter.setFont(font)
            painter.setPen(QColor(255,255,255,255 if n==1 else 142))
            painter.drawText(rect, Qt.AlignVCenter | Qt.AlignLeft,
                             QFontMetrics(font).elidedText(text, Qt.ElideRight, int(rect.width())))
        painter.end()

    def mousePressEvent(self,event):
        for n, rect in enumerate(self.targets):
            if rect.contains(event.position()):
                self.owner.select_line(self.owner.index+n-1)
                return

    def wheelEvent(self,event):
        w = self.owner
        if w.rows:
            w.index = min(len(w.rows)-1,max(0,w.index+(-1 if event.angleDelta().y()>0 else 1)))
            w.preview = time.monotonic()+3


class Overlay(QWidget):
    def __init__(self, test=False):
        super().__init__(None, Qt.Window | Qt.FramelessWindowHint | Qt.WindowStaysOnTopHint)
        self.setWindowTitle("Lilt")
        self.setAttribute(Qt.WA_TranslucentBackground)
        self.cfg = QSettings("Lilt","Overlay" if not test else "Test")
        self.pool = ThreadPoolExecutor(max_workers=3)
        self.pending = {}
        self.rows, self.times, self.track, self.hits = [], [], {}, []
        self.key, self.index, self.offset, self.preview = "", -1, 0, 0
        self.anchor, self.stamp, self.running = 0, time.monotonic(), False
        self.manual, self.timed, self.aligning, self.compact = False, False, False, False
        self.drag = None
        self.setStyleSheet("""
        QWidget {color:white;font-size:13px}
        QPushButton,QComboBox,QLineEdit {background:rgba(255,255,255,26);border:0;
          padding:6px 9px;border-radius:10px}
        QPushButton:hover,QPushButton:checked {background:rgba(255,255,255,65)}
        QComboBox QAbstractItemView {background:#342341;color:white}
        QToolTip {background:#30203b;color:white}
        QSlider::groove:horizontal {background:#ab8ca9;height:4px}
        QSlider::handle:horizontal {background:white;width:12px;margin:-4px 0;border-radius:6px}
        """)
        outer = QVBoxLayout(self)
        outer.setContentsMargins(18,14,18,12)

        def strip(layout):
            widget = QWidget()
            bar = QHBoxLayout(widget)
            bar.setContentsMargins(0,0,0,0)
            layout.addWidget(widget)
            return widget, bar

        def button(bar, label, call):
            b = QPushButton(label)
            b.clicked.connect(lambda checked=False: call())
            bar.addWidget(b)
            return b

        self.top, header = strip(outer)
        self.title = QLabel("♫   Lilt")
        self.title.setStyleSheet("font-size:16px;font-weight:bold")
        self.title.setTextFormat(Qt.PlainText)
        self.title.setMinimumWidth(60)
        self.title.setSizePolicy(QSizePolicy.Ignored,QSizePolicy.Preferred)
        header.addWidget(self.title,1)
        button(header,"Lyrics only",self.toggle_compact)
        button(header,"Settings",lambda:self.settings.setVisible(self.settings.isHidden()))
        button(header,"×",self.close)

        self.lyrics = Lyrics(self)
        outer.addWidget(self.lyrics,1)
        self.bottom = QWidget()
        outer.addWidget(self.bottom)
        foot = QVBoxLayout(self.bottom)
        foot.setContentsMargins(0,0,0,0)
        _, bar = strip(foot)
        button(bar,"Search",self.search_panel)
        self.clock = QLabel("0:00")
        bar.addWidget(self.clock,1)
        button(bar,"⏮",lambda:self.send("previous"))
        self.play = button(bar,"▶",self.toggle_play)
        button(bar,"⏭",lambda:self.send("next"))
        bar.addStretch()
        self.align = button(bar,"Align",self.toggle_align)
        self.note = QLabel("Drag the header to move • Lower-right corner to resize")
        self.note.setWordWrap(True)
        self.note.setStyleSheet("color:#ecd8ef;font-size:12px")
        foot.addWidget(self.note)
        self.find, search = strip(foot)
        self.query = QLineEdit()
        self.query.setPlaceholderText("Song and artist")
        self.query.returnPressed.connect(self.search)
        search.addWidget(self.query,1)
        button(search,"Search LRCLIB",self.search)
        button(search,"LRC",self.open_file)
        self.results = QComboBox()
        self.results.setMinimumContentsLength(10)
        self.results.setSizeAdjustPolicy(QComboBox.AdjustToMinimumContentsLengthWithIcon)
        self.results.activated.connect(self.choose)
        foot.addWidget(self.results)
        self.results.hide()
        self.find.hide()
        self.settings = QWidget()
        foot.addWidget(self.settings)
        prefs = QVBoxLayout(self.settings)
        prefs.setContentsMargins(0,0,0,0)
        _, options = strip(prefs)
        self.source = QComboBox()
        self.source.addItems(["Automatic","Manual timer"])
        self.source.currentIndexChanged.connect(self.change_source)
        options.addWidget(self.source,1)
        self.hindi = QCheckBox("Hinglish")
        self.hindi.setChecked(self.cfg.value("roman",True,type=bool))
        options.addWidget(self.hindi)
        button(options,"Open lyrics",self.open_file)
        _, timing = strip(prefs)
        button(timing,"−0.25 s",lambda:self.adjust(-.25))
        button(timing,"+0.25 s",lambda:self.adjust(.25))
        button(timing,"Reset",lambda:self.adjust(-self.offset))
        button(timing,"Start at 0",self.start_manual)
        _, sliders = strip(prefs)
        self.alpha, self.fontsize = QSlider(Qt.Horizontal), QSlider(Qt.Horizontal)
        for slider, name, low, high, default in ((self.alpha,"Opacity",0,100,89),(self.fontsize,"Text",16,46,29)):
            slider.setRange(low,high)
            slider.setValue(self.cfg.value(name,default,type=int))
            sliders.addWidget(QLabel(name))
            sliders.addWidget(slider,1)
            slider.valueChanged.connect(lambda _: self.update())
        self.settings.hide()
        _, last = strip(foot)
        self.auto = QCheckBox("Auto lyrics • Send song title and artist to LRCLIB")
        self.auto.setChecked(False if test else self.cfg.value("auto",False,type=bool))
        self.auto.toggled.connect(self.auto_changed)
        last.addWidget(self.auto,1)
        self.grip = QSizeGrip(self)
        self.grip.setFixedSize(20,20)
        last.addWidget(self.grip)
        self.setMinimumSize(400,310)
        self.resize(self.cfg.value("w",510,type=int),self.cfg.value("h",420,type=int))
        self.timer = QTimer(self)
        self.timer.timeout.connect(self.tick)
        self.poll = QTimer(self)
        self.poll.timeout.connect(lambda:self.submit("media",media,self.receive))
        if not test:
            self.timer.start(90)
            self.poll.start(900)
            self.submit("media",media,self.receive)

    def paintEvent(self,event):
        p = QPainter(self)
        p.setRenderHint(QPainter.Antialiasing)
        grad = QLinearGradient(0,0,self.width(),self.height())
        for stop, code in [(0,"#a53860"),(.5,"#562965"),(1,"#15172e")]:
            color = QColor(code)
            color.setAlphaF(.005 if self.bottom.isHidden() else max(.01,self.alpha.value()/100))
            grad.setColorAt(stop,color)
        p.setPen(QPen(QColor(255,255,255,35),1))
        p.setBrush(grad)
        p.drawRoundedRect(QRectF(self.rect()).adjusted(1,1,-1,-1),20,20)
        p.end()

    def mousePressEvent(self,event):
        if event.button()==Qt.LeftButton:
            if not self.windowHandle().startSystemMove():
                self.drag = event.globalPosition().toPoint()-self.pos()

    def mouseMoveEvent(self,event):
        if self.drag is not None:
            self.move(event.globalPosition().toPoint()-self.drag)

    def mouseReleaseEvent(self,event):
        self.drag = None

    def toggle_compact(self):
        self.compact = not self.compact
        self.top.findChildren(QPushButton)[0].setText("Keep controls" if self.compact else "Lyrics only")
        self.note.setText("Move the pointer away to hide controls." if self.compact else "")

    def leaveEvent(self,event):
        if self.compact and not QApplication.activePopupWidget():
            self.top.hide()
            self.bottom.hide()
            self.update()

    def enterEvent(self,event):
        self.top.show()
        self.bottom.show()
        self.update()

    def closeEvent(self,event):
        for name,val in [("w",self.width()),("h",self.height()),("roman",self.hindi.isChecked()),
                         ("Opacity",self.alpha.value()),("Text",self.fontsize.value()),("auto",self.auto.isChecked())]:
            self.cfg.setValue(name,val)
        self.pool.shutdown(wait=False,cancel_futures=True)

    def submit(self,key,func,callback):
        if key in self.pending:
            return
        self.pending[key] = (self.pool.submit(func),callback)

    def now(self):
        return self.anchor + (time.monotonic()-self.stamp if self.running else 0)

    def tick(self):
        for key,(future,callback) in list(self.pending.items()):
            if future.done():
                del self.pending[key]
                try:
                    callback(future.result())
                except FileNotFoundError:
                    self.note.setText("Install playerctl to follow Linux media, or use the manual timer.")
                except Exception:
                    self.note.setText("Search failed. Retry or open an LRC file." if key=="search" else "Check media access in the player.")
        t = max(0,self.now())
        self.clock.setText(f"{int(t)//60}:{int(t)%60:02}")
        self.play.setText("Ⅱ" if self.running else "▶")
        if not self.rows:
            return
        if self.timed and not self.aligning and self.preview < time.monotonic():
            self.index = bisect.bisect_right(self.times,t+self.offset)-1
        lines = []
        for i in range(self.index-1,self.index+2):
            line = self.rows[i][1] if 0<=i<len(self.rows) else ("• • •" if i==self.index else "")
            lines.append(roman(line) if self.hindi.isChecked() else line)
        if self.lyrics.lines != lines:
            self.lyrics.lines = lines
            self.lyrics.update()

    def change_source(self):
        self.manual = self.source.currentIndex()==1
        self.anchor,self.running = 0,False
        if not self.manual:
            self.key = ""
        self.note.setText("Press Play to start the timer." if self.manual else "Following media")

    def receive(self, tracks):
        for track in tracks:
            if self.source.findText(track["source"])<0:
                self.source.addItem(track["source"])
        if self.manual:
            return
        if self.source.currentIndex()>1:
            tracks = [t for t in tracks if t["source"]==self.source.currentText()]
        if not tracks:
            self.anchor,self.running = self.now(),False
            if not self.rows and not self.find.isVisible():
                self.note.setText("Play in Music or Spotify, or use Search and Start at 0." if MAC else "Play in an MPRIS player, or use Search and Start at 0.")
            return
        track = max(tracks,key=lambda t:t["playing"])
        key = json.dumps([track.get(k) for k in ("source","title","artist","album")])
        changed = self.key != key
        self.track,self.key = track,key
        self.anchor = track["position"] if track.get("position") is not None else (0 if changed else self.now())
        self.stamp,self.running = time.monotonic(),track["playing"]
        if changed:
            self.pending.pop("search",None)
            self.rows,self.index,self.offset = [],-1,0
            self.hits,self.timed = [],False
            self.results.hide()
            self.aligning = False
            self.align.setText("Align")
            song = track["title"]+"  ·  "+(track.get("artist") or "")
            self.title.setText(song)
            self.title.setToolTip(song)
            self.lyrics.lines = ["",track["title"],track.get("artist") or ""]
            self.lyrics.update()
            self.note.setText("Choose Search, open an LRC file or enable auto lyrics.")
            if self.auto.isChecked():
                self.search(True)

    def send(self,action,seconds=None):
        if self.track and not self.manual:
            self.pool.submit(control,self.track["source"],action,seconds)

    def start_manual(self):
        self.source.setCurrentIndex(1)
        self.anchor,self.stamp,self.running = 0,time.monotonic(),True
        self.note.setText("Manual timer • Select Automatic in Settings to follow playback.")

    def toggle_play(self):
        if not self.manual and self.track:
            self.send("play-pause")
        elif not self.manual:
            self.start_manual()
        else:
            self.anchor,self.stamp,self.running = self.now(),time.monotonic(),not self.running

    def search_panel(self):
        visible = self.find.isHidden()
        self.find.setVisible(visible)
        self.results.setVisible(visible and bool(self.hits))
        if visible:
            self.query.setText(self.song_query())
            self.query.setFocus()

    def song_query(self):
        return " ".join(self.track.get(k) or "" for k in ("title","artist")).strip()

    def auto_changed(self,enabled):
        self.cfg.setValue("auto",enabled)
        if enabled and self.track and not self.manual:
            self.search(True)
        elif not enabled:
            self.pending.pop("search",None)
            self.note.setText("Auto lyrics off")

    def search(self,automatic=False):
        query = self.song_query() if automatic else self.query.text().strip()
        if not query:
            return
        self.note.setText("Searching LRCLIB…")
        self.pending.pop("search",None)
        self.submit("search",lambda:lookup(query),lambda hits:self.matches(hits,automatic))

    def matches(self,hits,automatic):
        self.hits = sorted(hits,key=lambda h:rank(h,self.track))
        self.results.clear()
        if not hits:
            self.note.setText("No match. Try a shorter title or local lyrics.")
            return
        for h in self.hits:
            self.results.addItem(("Synced" if h.get("syncedLyrics") else "Plain")+"  ·  "+
                " — ".join(h.get(k) or "" for k in ("trackName","artistName","albumName")))
        if automatic and not any(rank(self.hits[0],self.track)[:2]):
            self.choose(0)
        else:
            self.note.setText("Choose a recording below.")
            self.find.show()
            self.results.show()
            self.results.setCurrentIndex(-1)
            self.results.setPlaceholderText("Select a version")

    def choose(self,i):
        if i<0:
            return
        h = self.hits[i]
        self.load(h.get("syncedLyrics") or h["plainLyrics"],h["trackName"])

    def open_file(self):
        path,_ = QFileDialog.getOpenFileName(self,"Open lyrics","","Lyrics (*.lrc *.txt)")
        if path:
            try:
                self.load(Path(path).read_text(encoding="utf-8-sig"),Path(path).stem)
            except (OSError,UnicodeError):
                self.note.setText("Use a UTF-8 LRC or text file.")

    def load(self,text,title):
        self.pending.pop("search",None)
        self.timed,self.rows = parse(text)
        self.times = [r[0] for r in self.rows]
        self.title.setText(title)
        self.find.hide()
        self.results.hide()
        self.preview,self.index = 0,0
        self.aligning = False
        self.align.setText("Align")
        self.pref = "offset/"+hashlib.sha256(text.encode()).hexdigest()
        self.offset = self.cfg.value(self.pref,0,type=float)
        self.note.setText("Scroll to browse • Align to correct timing" if self.timed else "Plain lyrics • Scroll to change lines")
        if not self.rows:
            self.lyrics.lines = ["","No lyrics",""]
            self.lyrics.update()
        self.tick()

    def toggle_align(self):
        if not self.timed:
            self.note.setText("Load synced lyrics first.")
            return
        self.aligning = not self.aligning
        self.align.setText("Cancel" if self.aligning else "Align")
        self.note.setText("Click the line as you hear it." if self.aligning else "")

    def adjust(self,delta):
        if self.rows and self.timed:
            self.offset += delta
            self.cfg.setValue(self.pref,self.offset)
            self.preview = 0
            self.note.setText(f"Lyrics {self.offset:+.2f} s")

    def select_line(self,i):
        if not 0<=i<len(self.rows):
            return
        if not self.timed:
            self.index = i
        elif self.aligning:
            self.toggle_align()
            self.adjust(self.times[i]-self.now()-self.offset+.02)
        elif self.manual:
            self.anchor,self.stamp = max(0,self.times[i]-self.offset),time.monotonic()
        else:
            self.send("position",max(0,self.times[i]-self.offset))


if __name__ == "__main__":
    test = "--test" in sys.argv
    if test:
        os.environ["QT_QPA_PLATFORM"] = "offscreen"
    app = QApplication(sys.argv)
    app.setApplicationName("Lilt")
    window = Overlay(test)
    window.show()
    if test:
        checks()
        window.hindi.setChecked(True)
        window.anchor = 3
        window.load("[00:00]A\n[00:02]तुम ही हो\n[00:05]B\n[00:08]C","Test")
        app.processEvents()
        assert window.lyrics.lines == ["A","tum hi ho","B"]
        window.resize(640,500)
        window.anchor = 6
        window.tick()
        assert window.lyrics.lines == ["tum hi ho","B","C"]
        assert not window.grab().isNull()
        window.close()
        print("Lilt overlay tests passed")
    else:
        sys.exit(app.exec())
