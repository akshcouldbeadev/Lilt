using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Windows.Storage.Streams;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Foundation;
using Windows.Media.Control;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
class Lilt:Window {
const string layout=@"<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Name='panel' CornerRadius='20' Padding='22,18' BorderThickness='1' BorderBrush='#35FFFFFF'>
<Border.Resources>
<Style TargetType='Button'>
<Setter Property='Background' Value='#12FFFFFF'/><Setter Property='Foreground' Value='White'/>
<Setter Property='Padding' Value='10,6'/><Setter Property='Margin' Value='2'/><Setter Property='Cursor' Value='Hand'/>
<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
<Border Name='b' CornerRadius='14' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#66517F'/></Trigger></ControlTemplate.Triggers>
</ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='TextBlock'><Setter Property='TextTrimming' Value='CharacterEllipsis'/><Setter Property='TextAlignment' Value='Center'/></Style>
</Border.Resources>
<Grid><Grid.RowDefinitions><RowDefinition Height='Auto'/><RowDefinition Height='*'/><RowDefinition Height='Auto'/></Grid.RowDefinitions>
<DockPanel Name='head'>
<StackPanel DockPanel.Dock='Right' Orientation='Horizontal'>
<Button Name='ghost' Content='Lyrics only' VerticalAlignment='Center' ToolTip='Move the mouse over the lyrics to restore controls'/>
<Button Name='settings' VerticalAlignment='Center' Content='&#xE713;' FontFamily='Segoe MDL2 Assets' ToolTip='Source, timing and appearance'/>
<Button Name='quit' VerticalAlignment='Center' FontFamily='Segoe MDL2 Assets' Content='&#xE8BB;' ToolTip='Close'/>
</StackPanel>
<Border DockPanel.Dock='Left' Width='52' Height='52' CornerRadius='10' Margin='0,0,12,0' Background='#28FFFFFF' Name='art'><TextBlock Name='music' Text='♫' FontSize='26' VerticalAlignment='Center'/></Border>
<StackPanel VerticalAlignment='Center'>
<TextBlock Name='title' Text='Lilt' TextAlignment='Left' FontWeight='SemiBold' FontSize='16'/>
<TextBlock Name='artist' Text='Now playing' TextAlignment='Left' Opacity='.68' FontSize='14'/>
</StackPanel>
</DockPanel>
<Grid Name='stage' Grid.Row='1' Margin='4,12' ClipToBounds='True' Background='Transparent'>
<Canvas Name='roll' Visibility='Collapsed'/>
<StackPanel Name='empty' VerticalAlignment='Center'>
<TextBlock Name='line' TextAlignment='Left' FontSize='31' TextWrapping='Wrap' FontWeight='Bold' Text='Play a song in your browser'/>
<TextBlock Name='next' TextAlignment='Left' TextWrapping='Wrap' Margin='0,14,0,0' Opacity='.62' FontSize='19' Text='Or search by song and artist below'/>
</StackPanel></Grid>
<ScrollViewer Grid.Row='2' Name='tray' MaxHeight='340' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'><StackPanel Name='foot'>
<Border Name='track' Height='16' Background='Transparent' Cursor='Hand'><Border Background='#44FFFFFF' Height='5' CornerRadius='3'><Border Name='fill' Background='White' HorizontalAlignment='Left' Width='0' CornerRadius='3'/></Border></Border>
<Grid><TextBlock Name='clock' Opacity='.75' FontSize='12' TextAlignment='Left'/><TextBlock Name='remain' Opacity='.75' FontSize='12' TextAlignment='Right'/></Grid>
<Grid>
<Button Name='find' HorizontalAlignment='Left' FontFamily='Segoe MDL2 Assets' Content='&#xE721;' ToolTip='Search lyrics'/>
<StackPanel Orientation='Horizontal' HorizontalAlignment='Center'>
<Button Name='back' FontSize='22' Background='Transparent' FontFamily='Segoe MDL2 Assets' Content='&#xE892;' ToolTip='Previous track'/>
<Button Name='play' FontSize='28' Margin='14,0' Background='Transparent' FontFamily='Segoe MDL2 Assets' Content='&#xE768;' ToolTip='Play or pause'/>
<Button Name='skip' FontSize='22' Background='Transparent' FontFamily='Segoe MDL2 Assets' Content='&#xE893;' ToolTip='Next track'/>
</StackPanel>
<Button Name='sync' HorizontalAlignment='Right' Content='Align' ToolTip='Click Align, then the line being sung'/>
</Grid>
<StackPanel Name='consent' Margin='0,8,0,2'>
<TextBlock TextWrapping='Wrap' Text='Auto lyrics sends the current title and artist to LRCLIB.' Foreground='#D4D3E0'/>
<Button Name='enable' Content='Enable auto lyrics' Background='#28FFFFFF'/>
</StackPanel>
<StackPanel Name='search' Visibility='Collapsed' Margin='0,9,0,0'>
<DockPanel><Button DockPanel.Dock='Right' Name='go' Content='Search LRCLIB'/><TextBox Name='query' Padding='6' VerticalContentAlignment='Center'/></DockPanel>
<ListBox Name='results' MaxHeight='126' Visibility='Collapsed' Background='#252539' Foreground='White' BorderThickness='0'/>
</StackPanel>
<StackPanel Name='options' Visibility='Collapsed' Margin='0,10,0,0'>
<DockPanel><Button DockPanel.Dock='Right' Name='refresh' Content='Refresh'/><ComboBox Name='sources' VerticalContentAlignment='Center'/></DockPanel>
<DockPanel Margin='0,6'><TextBlock Text='Background' Width='90'/><TextBlock DockPanel.Dock='Right' Text='Size' Width='48'/><Slider Name='size' DockPanel.Dock='Right' Minimum='16' Maximum='42' Value='30' Width='85'/><Slider Name='alpha' Minimum='0' Maximum='1' Value='.90'/></DockPanel>
<WrapPanel HorizontalAlignment='Center'><Button Name='less' Content='−0.25 s'/><Button Name='more' Content='+0.25 s'/><Button Name='reset' Content='Reset'/><Button Name='start' Content='Start at 0'/><Button Name='pause' Content='Hold'/><Button Name='file' Content='LRC'/></WrapPanel>
<Button Name='lang' ToolTip='Switch between Roman letters and the original lyrics'/><Button Name='autos' Content='Auto lyrics off'/>
<TextBlock TextWrapping='Wrap' Text='Scroll to browse. Align saves the timing for this song.' Foreground='#CED0DF'/>
</StackPanel>
<TextBlock Name='note' TextWrapping='Wrap' Foreground='#FFE3AC' Margin='0,3,0,0'/>
</StackPanel></ScrollViewer>
<TextBlock Grid.Row='2' Name='grip' Text='◢' FontFamily='Segoe UI Symbol' HorizontalAlignment='Right' VerticalAlignment='Bottom' Margin='0,0,-14,-13' Opacity='.65' IsHitTestVisible='False'/>
</Grid></Border>";
Border root;
T E<T>(string n) where T:FrameworkElement{return (T)root.FindName(n);}
Button B(string n){return E<Button>(n);}
void Text(string n,string v){E<TextBlock>(n).Text=v??"";}
void ShowPart(string n,bool on){E<FrameworkElement>(n).Visibility=on?Visibility.Visible:Visibility.Collapsed;}
void Toggle(string n){ShowPart(n,E<FrameworkElement>(n).Visibility!=Visibility.Visible);Fit();}
bool roman=true;
string settingsFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lilt-window.txt");
void SaveWindow(){try{File.WriteAllText(settingsFile,Math.Round(Width)+" "+Math.Round(Height)+" "+roman);}catch{Text("note","Unable to save window preferences.");}}
void RestoreWindow(){
var a=SystemParameters.WorkArea;MinWidth=370;MinHeight=340;Width=500;Height=560;
try{var p=File.ReadAllText(settingsFile).Split(' ');Width=Math.Max(MinWidth,int.Parse(p[0]));Height=Math.Max(MinHeight,int.Parse(p[1]));roman=bool.Parse(p[2]);}catch{}
Width=Math.Min(Width,a.Width);Height=Math.Min(Height,a.Height);
Left=Math.Max(a.Left,a.Right-Width-24);Top=Math.Max(a.Top,Math.Min(a.Top+48,a.Bottom-Height));}
int edges;System.Windows.Point first;System.Windows.Rect initial;
int HitEdges(System.Windows.Point p){
double pad=(p.X<20||p.X>ActualWidth-20)&&(p.Y<20||p.Y>ActualHeight-20)?20:8;
return (p.X<pad?1:p.X>ActualWidth-pad?2:0)|(p.Y<pad?4:p.Y>ActualHeight-pad?8:0);}
void ResizeBy(double x,double y){
double w=Math.Max(MinWidth,initial.Width+((edges&1)!=0?-x:(edges&2)!=0?x:0));
double h=Math.Max(MinHeight,initial.Height+((edges&4)!=0?-y:(edges&8)!=0?y:0));
if((edges&1)!=0)Left=initial.Right-w;if((edges&4)!=0)Top=initial.Bottom-h;
Width=w;Height=h;}
void SetupResize(){
PreviewMouseMove+=(s,e)=>{
if(edges!=0){var delta=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(PointToScreen(e.GetPosition(this))-first);ResizeBy(delta.X,delta.Y);e.Handled=true;return;}
int n=HitEdges(e.GetPosition(this));ForceCursor=n!=0;Cursor=n==0?null:n<=2?Cursors.SizeWE:n==4||n==8?Cursors.SizeNS:n==5||n==10?Cursors.SizeNWSE:Cursors.SizeNESW;};
PreviewMouseLeftButtonDown+=(s,e)=>{int n=HitEdges(e.GetPosition(this));if(n==0)return;
first=PointToScreen(e.GetPosition(this));initial=new System.Windows.Rect(Left,Top,ActualWidth,ActualHeight);
if(CaptureMouse()){edges=n;e.Handled=true;}};
PreviewMouseLeftButtonUp+=(s,e)=>{if(edges!=0){e.Handled=true;ReleaseMouseCapture();}};
LostMouseCapture+=(s,e)=>{if(edges!=0){edges=0;ForceCursor=false;Cursor=null;SaveWindow();}};
SizeChanged+=(s,e)=>E<ScrollViewer>("tray").MaxHeight=Math.Max(120,e.NewSize.Height-220);
}
static readonly Dictionary<string,string> common=new Dictionary<string,string>();
static readonly Dictionary<char,string> letters=new Dictionary<char,string>();
static Lilt(){
foreach(var pair in ("अ:a आ:aa इ:i ई:ee उ:u ऊ:oo ऋ:ri ए:e ऐ:ai ओ:o औ:au ऑ:aw ऍ:e ा:aa ि:i ी:ee ु:u ू:oo ृ:ri े:e ै:ai ो:o ौ:au ॉ:aw ॅ:e क:k ख:kh ग:g घ:gh ङ:ng च:ch छ:chh ज:j झ:jh ञ:ny ट:t ठ:th ड:d ढ:dh ण:n त:t थ:th द:d ध:dh न:n प:p फ:ph ब:b भ:bh म:m य:y र:r ल:l व:v श:sh ष:sh स:s ह:h ळ:l ॐ:om ः:h").Split(' '))letters[pair[0]]=pair.Substring(2);
foreach(var pair in ("मैं:main में:mein मैंनें:maine मैंने:maine हैं:hain है:hai हूँ:hoon हूं:hoon हो:ho होठों:honthon हम:hum मुझे:mujhe मेरी:meri मेरा:mera मेरे:mere तेरा:tera तेरी:teri तेरे:tere तू:tu तुम:tum तुझसे:tujhse तुझे:tujhe ये:yeh यह:yeh वो:woh वह:woh नहीं:nahin नही:nahi भी:bhi कोई:koi कभी:kabhi क्यों:kyun क्यूँ:kyun क्या:kya यहाँ:yahaan यहां:yahaan वहाँ:wahaan कहाँ:kahaan कहां:kahaan जहाँ:jahaan कैसे:kaise जैसे:jaise लिए:liye चाहिए:chahiye हुई:hui हुआ:hua हुईं:huin हुए:hue था:tha थी:thi थीम:theme ना:na की:ki सी:si तो:to से:se जो:jo और:aur या:ya ही:hi आओ:aao आप:aap अपने:apne अपना:apna अपनी:apni तुम्हें:tumhein तुम्हारे:tumhare तुम्हारा:tumhara तुमसे:tumse तुझको:tujhko हमसे:humse हमको:humko हमनें:humne इतना:itna इतनी:itni दिल:dil प्यार:pyaar इश्क:ishq मोहब्बत:mohabbat ज़िंदगी:zindagi जिंदगी:zindagi ज़िन्दगी:zindagi जिन्दगी:zindagi दुनिया:duniya आँखों:aankhon आंखों:aankhon आँखें:aankhein आंखें:aankhein आँख:aankh साँसों:saanson सांसों:saanson रात:raat चाँद:chaand चांद:chaand हाँ:haan हां:haan राहों:raahon बातें:baatein यादें:yaadein जाने:jaane जान:jaan गया:gaya गयी:gayi गई:gayi गए:gaye आया:aaya आये:aaye आए:aaye जाए:jaaye जाये:jaaye बिना:bina साथ:saath करता:karta करती:karti करते:karte रहता:rehta रहती:rehti कहते:kehte कहना:kehna रहना:rehna रह:reh कह:keh रहे:rahe रही:rahi लगा:laga लगी:lagi अच्छा:achha अच्छी:achhi सपने:sapne अपना:apna धड़कन:dhadkan ख़ुद:khud खुद:khud खुशी:khushi ख़ुशी:khushi बस:bas फिर:phir बरसात:barsaat तेरी:teri ऐसी:aisi कैसी:kaisi हमेशा:hamesha तेरा:tera होना:hona अब:ab जब:jab तब:tab कब:kab सब:sab कर:kar पर:par").Split(' ')){
var kv=pair.Split(':');common[kv[0].Normalize()]=kv[1];}}
static string Word(Match m){
string w=m.Value.Normalize();string known;if(common.TryGetValue(w,out known))return known;
var output=new System.Text.StringBuilder();bool vowel=false;
for(int i=0;i<w.Length;i++){
char ch=w[i];char next=i+1<w.Length?w[i+1]:' ';
if(ch=='्'||ch=='़'||ch=='\u200d'||ch=='\u200c')continue;
if(ch=='ं'||ch=='ँ'){output.Append("पफबभम".Contains(next)?"m":"n");continue;}
string part;if(!letters.TryGetValue(ch,out part)){output.Append(ch);continue;}
bool consonant=ch>='क'&&ch<='ह';
if(consonant&&next=='़'){int k="कखगजडढफय".IndexOf(ch);if(k>=0)part=new[]{"q","kh","gh","z","d","dh","f","y"}[k];i++;next=i+1<w.Length?w[i+1]:' ';}
output.Append(part);
if(!consonant){vowel=true;continue;}
if(next=='्'||"ािीुूृेैोौॉॅ".Contains(next))continue;
bool omit=vowel&&(i+1==w.Length||(next>='क'&&next<='ह'&&i+2<w.Length&&"ािीुूृेैोौॉॅ".Contains(w[i+2])));
if(!omit){output.Append("a");vowel=true;}else vowel=false;
}
return output.ToString();}
static string Romanize(string line){return Regex.Replace(line,@"[ऀ-ॣॐ\u200d\u200c]+",Word).Replace("।",".").Replace("॥",".");}
void UpdateScript(){B("lang").Content=roman?"Hindi lyrics  ·  Hinglish":"Hindi lyrics  ·  देवनागरी";if(rows.Count>0){ClearRoll();Reflow();}}

void Fit(){UpdateLayout();if(E<StackPanel>("options").IsVisible||E<StackPanel>("search").IsVisible)E<ScrollViewer>("tray").ScrollToEnd();else E<ScrollViewer>("tray").ScrollToTop();}
Manager manager; Session session,chosen;
List<Session> sessions=new List<Session>();
string key="",song="",artist="",pref=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lilt-auto.txt");
bool auto,busy,playing,hasTime,manual,hold,compact,refreshing,locked;
double position,duration,shift;
DateTime sampled,started;
int generation,tick,index=-1;
class Row{public double t;public string s;}
List<Row> rows=new List<Row>();bool timed;
public class Hit{public long id{get;set;} public string albumName{get;set;} public string trackName{get;set;} public string artistName{get;set;} public string syncedLyrics{get;set;} public string plainLyrics{get;set;} public double? duration{get;set;}public override string ToString(){return (String.IsNullOrWhiteSpace(syncedLyrics)?"Text":"Synced")+"  "+Time(duration??0)+"  "+trackName+" — "+artistName+"  /  "+albumName;}}
static HttpClient http=new HttpClient{Timeout=TimeSpan.FromSeconds(12)};
static async Task<T> Read<T>(IAsyncOperation<T> op){
for(int i=0;op.Status==AsyncStatus.Started;i++){if(i>200)throw new TimeoutException();await Task.Delay(15);}return op.GetResults();}
static string Time(double d){int s=(int)Math.Max(0,d);return (s/60)+":"+(s%60).ToString("00");}
Lilt(){
Title="Lilt • Floating lyrics";WindowStyle=WindowStyle.None;AllowsTransparency=true;Topmost=true;ResizeMode=ResizeMode.NoResize;Background=Brushes.Transparent;Foreground=Brushes.White;FontFamily=new FontFamily("Segoe UI");FontSize=13;
SizeToContent=SizeToContent.Manual;RestoreWindow();
root=(Border)System.Windows.Markup.XamlReader.Parse(layout);Content=root;SetupResize();UpdateScript();B("lang").Click+=(s,e)=>{roman=!roman;UpdateScript();SaveWindow();};
auto=File.Exists(pref) && !Environment.GetCommandLineArgs().Contains("manual");AutoUI();Paint();
MouseLeftButtonDown+=(s,e)=>{if(e.ButtonState==MouseButtonState.Pressed)DragMove();};
MouseEnter+=(s,e)=>Chrome(true);MouseLeave+=(s,e)=>{if(!E<ComboBox>("sources").IsDropDownOpen)Chrome(!compact);};
B("ghost").Click+=(s,e)=>{compact=!compact;B("ghost").Content=compact?"Keep controls":"Lyrics only";};
B("quit").Click+=(s,e)=>Close();
B("settings").Click+=async(s,e)=>{Toggle("options");await Sources();};
B("refresh").Click+=async(s,e)=>await Sources();
E<ComboBox>("sources").SelectionChanged+=(s,e)=>{if(refreshing)return;int i=E<ComboBox>("sources").SelectedIndex;chosen=i>0?sessions[i-1]:null;key=null;};
B("find").Click+=(s,e)=>{Toggle("search");var q=E<TextBox>("query");q.Text=(song+" "+artist).Trim();q.Focus();q.SelectAll();};
B("go").Click+=(s,e)=>Search(false);
E<TextBox>("query").KeyDown+=(s,e)=>{if(e.Key==Key.Enter)Search(false);};
E<ListBox>("results").SelectionChanged+=(s,e)=>{var h=E<ListBox>("results").SelectedItem as Hit;if(h!=null){generation++;locked=true;LoadHit(h);ShowPart("search",false);Fit();}};
B("enable").Click+=(s,e)=>SetAuto(true);B("autos").Click+=(s,e)=>SetAuto(!auto);
B("back").Click+=(s,e)=>Control(-1);B("play").Click+=(s,e)=>Control(0);B("skip").Click+=(s,e)=>Control(1);
E<Slider>("alpha").ValueChanged+=(s,e)=>Paint();E<Slider>("size").ValueChanged+=(s,e)=>{E<TextBlock>("line").FontSize=E<Slider>("size").Value;Reflow();};
E<Grid>("stage").SizeChanged+=(s,e)=>Reflow();
B("sync").Click+=(s,e)=>{
if(!timed||rows.Count==0){Text("note","Select a Synced version in Search to align lyrics.");return;}
if(!hasTime&&!manual){Text("note","Start the timer in settings first.");return;}
AlignMode(!aligning);};
E<Border>("track").MouseLeftButtonDown+=(s,e)=>{e.Handled=true;if(duration>0)Seek(duration*e.GetPosition((IInputElement)s).X/((Border)s).ActualWidth);};
B("less").Click+=(s,e)=>Adjust(-.25);B("more").Click+=(s,e)=>Adjust(.25);
B("start").Click+=(s,e)=>Start(0,false);B("pause").Click+=(s,e)=>Start(Now(),!hold);
B("reset").Click+=(s,e)=>{manual=hold=false;shift=0;offset=0;SaveTiming();AlignMode(false);B("pause").Content="Hold";};
B("file").Click+=(s,e)=>{var d=new Microsoft.Win32.OpenFileDialog{Filter="Lyrics|*.lrc;*.txt"};if(d.ShowDialog(this)==true)try{generation++;locked=true;LoadHit(new Hit{trackName=Path.GetFileNameWithoutExtension(d.FileName),syncedLyrics=File.ReadAllText(d.FileName)});}catch{Text("note","Could not read the file.");}};
E<Grid>("stage").AddHandler(Mouse.MouseWheelEvent,new MouseWheelEventHandler((s,e)=>{if(rows.Count==0)return;int i=Math.Max(0,Math.Min(rows.Count-1,index+(e.Delta>0?-1:1)));browseUntil=DateTime.UtcNow.AddSeconds(3);Display(i);}));
var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};timer.Tick+=(s,e)=>{if(tick++%6==0)Poll();Draw();};Loaded+=(s,e)=>{timer.Start();Poll();};
}
void Chrome(bool on){if(on==(E<StackPanel>("foot").Visibility==Visibility.Visible))return;ShowPart("grip",on);ShowPart("head",on);ShowPart("foot",on);Paint();if(on)Fit();}
BitmapSource cover;
void Paint(){
bool clear=compact&&!IsMouseOver;root.BorderThickness=new Thickness(clear?0:1);
Color a=Color.FromRgb(150,45,81),b=Color.FromRgb(85,45,109),c=Color.FromRgb(27,22,47);
if(cover!=null){
var src=new FormatConvertedBitmap(cover,PixelFormats.Bgra32,null,0);
var small=new TransformedBitmap(src,new ScaleTransform(8.0/src.PixelWidth,8.0/src.PixelHeight));
byte[] px=new byte[256];small.CopyPixels(px,32,0);
Func<int,int,double,Color> sample=(lo,hi,gain)=>{
int r=0,g=0,v=0;for(int j=lo;j<hi;j++){r+=px[j*4+2];g+=px[j*4+1];v+=px[j*4];}
double scale=gain/Math.Max(80*(hi-lo),Math.Max(r,Math.Max(g,v)));
return Color.FromRgb((byte)(18+r*scale),(byte)(13+g*scale),(byte)(24+v*scale));};
a=sample(0,24,124);b=sample(24,48,87);c=sample(48,64,43);}
var brush=new LinearGradientBrush(a,c,64);brush.GradientStops.Add(new GradientStop(b,.52));brush.Opacity=clear?.004:Math.Max(.004,E<Slider>("alpha").Value);root.Background=brush;
}
async void Artwork(GlobalSystemMediaTransportControlsSessionMediaProperties p,string k){
cover=null;Paint();var art=E<Border>("art");art.Background=new SolidColorBrush(Color.FromArgb(40,255,255,255));ShowPart("music",true);
try{
if(p==null||p.Thumbnail==null)return;
using(var stream=await Read(p.Thumbnail.OpenReadAsync())){
if(stream.Size>10000000||stream.Size==0)return;
using(var reader=new DataReader(stream.GetInputStreamAt(0))){
uint n=await Read(reader.LoadAsync((uint)stream.Size));if(key!=k)return;
var bytes=new byte[n];reader.ReadBytes(bytes);
var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.DecodePixelWidth=128;bmp.StreamSource=new MemoryStream(bytes);bmp.EndInit();bmp.Freeze();
cover=bmp;art.Background=new ImageBrush(cover){Stretch=Stretch.UniformToFill};ShowPart("music",false);Paint();}}}
catch{if(key==k){cover=null;Paint();}}}
async void Seek(double seconds){
try{if(session!=null&&await Read(session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(Math.Max(0,seconds)).Ticks))){manual=hold=false;shift=0;position=seconds;sampled=DateTime.UtcNow;Text("note","");Draw();return;}}catch{}
Text("note","This source controls seeking. Use its playback bar.");}
Dictionary<int,TextBlock> labels=new Dictionary<int,TextBlock>();
void ClearRoll(){labels.Clear();E<Canvas>("roll").Children.Clear();ShowPart("roll",false);ShowPart("empty",true);}
void Reflow(){if(rows.Count>0)Display(index);}
void Tween(UIElement t,DependencyProperty prop,double end,bool motion,int delay){
double start=(double)t.GetValue(prop);t.BeginAnimation(prop,null);t.SetValue(prop,end);
if(motion)t.BeginAnimation(prop,new DoubleAnimation(start,end,TimeSpan.FromMilliseconds(470)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},BeginTime=TimeSpan.FromMilliseconds(delay),FillBehavior=FillBehavior.Stop});}
void Display(int i){
var stage=E<Grid>("stage");var canvas=E<Canvas>("roll");bool motion=labels.Count>0&&Math.Abs(index-i)==1;index=i;
ShowPart("empty",false);ShowPart("roll",true);
double width=Math.Max(120,stage.ActualWidth>0?stage.ActualWidth-6:Width-60),size=E<Slider>("size").Value;
int lo=i<0?-1:Math.Max(0,i-1),hi=Math.Min(rows.Count-1,i+1);
double height=stage.ActualHeight>0?stage.ActualHeight:300;
double step=Math.Min(size*1.45+14,height/3);
foreach(int j in labels.Keys.Where(j=>j<lo||j>hi).ToArray()){canvas.Children.Remove(labels[j]);labels.Remove(j);}
for(int j=lo;j<=hi;j++){
if(!labels.ContainsKey(j)){
int n=j;var label=new TextBlock{Text=j<0?"• • •":roman?Romanize(rows[j].s):rows[j].s,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,Foreground=Brushes.White,Cursor=Cursors.Hand,Effect=new System.Windows.Media.Effects.BlurEffect{Radius=0}};
label.TextAlignment=TextAlignment.Left;label.TextTrimming=TextTrimming.None;
label.MouseLeftButtonDown+=(s,e)=>{e.Handled=true;if(n<0)return;if(!timed)Display(n);else if(aligning){AlignMode(false);Adjust(rows[n].t-Now()+.02);}else if(manual||!hasTime)Start(rows[n].t,false);else Seek(rows[n].t);};
labels[j]=label;canvas.Children.Add(label);}
var l=labels[j];l.TextWrapping=TextWrapping.NoWrap;l.TextTrimming=TextTrimming.CharacterEllipsis;
l.Width=double.NaN;l.FontSize=Math.Max(10,Math.Min(size,step*.66));
l.Measure(new System.Windows.Size(double.PositiveInfinity,double.PositiveInfinity));
if(l.DesiredSize.Width>width)l.FontSize=Math.Max(10,l.FontSize*(width-2)/l.DesiredSize.Width);
l.ToolTip=l.Text;l.Width=width;l.Measure(new System.Windows.Size(width,double.PositiveInfinity));}
for(int j=lo;j<=hi;j++){
double y=height*.5+(j-i)*step-labels[j].DesiredSize.Height*.5;
var l=labels[j];int d=Math.Abs(j-i);bool animate=motion&&!double.IsNaN(Canvas.GetTop(l));
Tween(l,Canvas.TopProperty,y,animate,Math.Min(d,4)*32);
Tween(l,OpacityProperty,d==0?1:.55,animate,0);
var blur=(System.Windows.Media.Effects.BlurEffect)l.Effect;
double target=d==0?0:1.1;
if(animate)blur.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty,new DoubleAnimation(target,TimeSpan.FromMilliseconds(340)));else{blur.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty,null);blur.Radius=target;}
}}
void AutoUI(){ShowPart("consent",!auto);B("autos").Content=auto?"Disable auto lyrics":"Enable auto lyrics via LRCLIB";}
void SetAuto(bool v){auto=v;generation++;AutoUI();try{if(v)File.WriteAllText(pref,"enabled");else if(File.Exists(pref))File.Delete(pref);}catch{Text("note","Setting could not be saved.");}if(v&&song!=""){locked=false;Search(true);}else Text("note","");}
async Task Sources(){
if(manager==null||refreshing)return;refreshing=true;
try{var c=E<ComboBox>("sources");sessions=manager.GetSessions().ToList();c.Items.Clear();c.Items.Add("Follow Windows media controls");foreach(var x in sessions){try{c.Items.Add(x.SourceAppUserModelId+" • "+(await Read(x.TryGetMediaPropertiesAsync())).Title);}catch{c.Items.Add("Unavailable");}}c.SelectedIndex=sessions.IndexOf(chosen)+1;}catch{Text("note","Refresh sources to try again.");}finally{refreshing=false;}}
async void Control(int n){try{if(session!=null&&await Read(n==0?session.TryTogglePlayPauseAsync():n<0?session.TrySkipPreviousAsync():session.TrySkipNextAsync()))return;}catch{}Text("note","Use playback controls in the source app.");}
async void Delayed(int g){await Task.Delay(850);if(g==generation&&!locked&&auto)Search(true);}
string album="";
double offset;
long version;
bool aligning;
DateTime browseUntil;
string StorePath(){
if(song=="")return null;
var bytes=System.Text.Encoding.UTF8.GetBytes(song+"\n"+artist+"\n"+album);
using(var sha=System.Security.Cryptography.SHA256.Create())
return Path.Combine(Path.GetDirectoryName(pref),"LiltTiming",BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","")+".txt");}
void SaveTiming(){
try{string path=StorePath();if(path==null)return;Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,version+"|"+offset.ToString("R",System.Globalization.CultureInfo.InvariantCulture));}
catch{Text("note","Timing applied for this session only.");}}
void RestoreTiming(){
offset=0;version=0;
try{string path=StorePath();if(!File.Exists(path))return;var parts=File.ReadAllText(path).Split('|');version=long.Parse(parts[0]);offset=double.Parse(parts[1],System.Globalization.CultureInfo.InvariantCulture);}catch{offset=0;version=0;}}
void AlignMode(bool on){
aligning=on;browseUntil=DateTime.MinValue;B("sync").Content=on?"Cancel":"Align";
Text("note",on?"Scroll to the line, then click it as the singing starts.":"");}
void Adjust(double seconds){
if(!timed||rows.Count==0)return;
offset+=seconds;browseUntil=DateTime.MinValue;Draw();
Text("note","Lyrics  "+offset.ToString("+0.00;-0.00;0.00")+" s  •  Reset in settings");if(!manual)SaveTiming();}
List<Hit> Rank(List<Hit> hits){
return hits.OrderByDescending(h=>version>0&&version==h.id)
.ThenByDescending(h=>Clean(h.trackName)==Clean(song))
.ThenByDescending(h=>Clean(h.artistName)==Clean(artist))
.ThenByDescending(h=>!String.IsNullOrWhiteSpace(h.syncedLyrics))
.ThenByDescending(h=>duration>0&&Math.Abs((h.duration??0)-duration)<=2)
.ThenByDescending(h=>album!=""&&Clean(h.albumName)==Clean(album))
.ThenBy(h=>duration>0?Math.Abs((h.duration??0)-duration):0).ToList();}
double rate=1;
async void Poll(){
if(busy)return;busy=true;
try{
if(manager==null)manager=await Read(Manager.RequestAsync());
var x=chosen??manager.GetCurrentSession();
var p=x==null?null:await Read(x.TryGetMediaPropertiesAsync());
if(x!=null&&chosen!=null&&chosen!=x)return;
session=x;playing=hasTime=false;duration=position=0;
if(x!=null){
var info=x.GetPlaybackInfo();playing=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;rate=info.PlaybackRate??1;if(rate<=0)rate=1;
try{var t=x.GetTimelineProperties();position=t.Position.TotalSeconds;duration=t.EndTime.TotalSeconds;if(duration<=0&&t.MaxSeekTime.TotalSeconds<86400)duration=t.MaxSeekTime.TotalSeconds;sampled=t.LastUpdatedTime.UtcDateTime;
hasTime=sampled.Year>2000&&(position>0||duration>0||(playing&&DateTime.UtcNow-sampled<TimeSpan.FromMinutes(30)));}catch{hasTime=false;}
}
B("play").Content=playing?"\uE769":"\uE768";
song=p==null?"":(p.Title??"").Trim();artist=p==null?"":(p.Artist??"").Trim();
album=p==null?"":(p.AlbumTitle??"").Trim();string k=(x==null?"":x.SourceAppUserModelId)+"|"+song+"|"+artist+"|"+album;
if(k!=key && !(locked && song=="" && key!=null)){
key=k;generation++;locked=false;AlignMode(false);RestoreTiming();
manual=hold=false;shift=0;B("pause").Content="Hold";rows.Clear();index=-1;
Text("title",song==""?"Lilt":song);Text("artist",artist==""?"Now playing":artist);Text("note","");
ClearRoll();Artwork(p,k);
Text("line",song==""?"Play a song in your browser":auto?"Finding lyrics…":"Ready for lyrics");
Text("next",song==""?"Or use the search button below":auto?"":"Enable auto lyrics or search for a song.");
ShowPart("results",false);Fit();
if(auto&&song!="")Delayed(generation);
}
}catch{if(chosen!=null){chosen=null;key=null;}Text("note","Media unavailable. Try Refresh in settings or search manually.");}finally{busy=false;}
}
void Start(double t,bool freeze){manual=true;hold=freeze;shift=t;started=DateTime.UtcNow;B("pause").Content=hold?"Resume":"Hold";}
double Now(){if(manual)return shift+(hold?0:(DateTime.UtcNow-started).TotalSeconds);
if(!hasTime)return shift+position;
double t=position+(playing?Math.Max(0,(DateTime.UtcNow-sampled).TotalSeconds)*rate:0);
return shift+(duration>0?Math.Min(duration,t):t);}
void Draw(){
double t=Now();Text("clock",manual?"Timer  "+Time(t):!hasTime?"No timing":Time(t));Text("remain",duration>0?"−"+Time(duration-t):"");
E<Border>("fill").Width=duration>0?E<Border>("track").ActualWidth*Math.Min(1,Math.Max(0,t/duration)):0;
if(timed&&rows.Count>0&&!aligning&&DateTime.UtcNow>=browseUntil){int i=rows.FindLastIndex(r=>r.t<=t+offset);if(i!=index)Display(i);}
}
static List<Row> Parse(string raw){
var list=new List<Row>();var stamp=new Regex(@"\[(\d{1,5}):(\d{1,2})(?:[.:](\d{1,3}))?\]");
var offset=Regex.Match(raw,@"(?i)\[offset:\s*([+-]?\d+)\]");int ms;Int32.TryParse(offset.Groups[1].Value,out ms);
foreach(string l in raw.Split('\n')){
string v=Regex.Replace(stamp.Replace(l,""),@"<\d+:\d+([.]\d+)?>","").Trim();
foreach(Match m in stamp.Matches(l))list.Add(new Row{s=v==""?"♪":v,t=int.Parse(m.Groups[1].Value)*60+int.Parse(m.Groups[2].Value)+(int.Parse(m.Groups[3].Value.PadRight(3,'0'))-(double)ms)/1000});}
return list.OrderBy(r=>r.t).ToList();}
void LoadHit(Hit h){
AlignMode(false);if(h.id!=version){offset=0;version=h.id;}if(locked&&version>0)SaveTiming();rows=Parse(h.syncedLyrics??"");timed=rows.Count>0;
if(!timed)rows=(h.plainLyrics??h.syncedLyrics??"").Split('\n').Where(l=>l.Trim()!="").Select(l=>new Row{s=l.Trim()}).ToList();
if(rows.Count==0){Text("note","No lyrics in this file.");return;}
ClearRoll();Text("title",h.trackName);Text("artist",h.artistName??artist);
Display(timed?rows.FindLastIndex(r=>r.t<=Now()+offset):0);
Fit();Text("note",!timed?"Plain lyrics • Scroll to change lines":!hasTime&&!manual?"No playback time. Use Start at 0 in settings or scroll.":"");}
static string Clean(string s){return Regex.Replace((s??"").ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
static async Task<List<Hit>> Lookup(string q){
var json=await http.GetStringAsync("https://lrclib.net/api/search?q="+Uri.EscapeDataString(q));
return new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<List<Hit>>(json).Where(h=>!String.IsNullOrWhiteSpace(h.syncedLyrics)||!String.IsNullOrWhiteSpace(h.plainLyrics)).ToList();}
async void Search(bool automatic){
string q=automatic?(song+" "+artist).Trim():E<TextBox>("query").Text.Trim();
if(q=="")return;int g=++generation;Text("note","Searching LRCLIB…");ShowPart("results",false);Fit();
try{
var hits=await Lookup(q);if(g!=generation)return;
var sorted=Rank(hits);
if(automatic&&sorted.Count>0){
var h=sorted[0];if((version>0&&h.id==version)||(Clean(h.trackName)==Clean(song)&&(artist==""||Clean(artist)==Clean(h.artistName)))){LoadHit(h);return;}}
if(rows.Count==0)Text("line",hits.Count==0?"No lyrics found":"Choose a version");Text("note",hits.Count==0?"No lyrics found. Try a shorter title or open an LRC file.":"Choose a match below.");
ShowPart("search",true);E<TextBox>("query").Text=q;E<ListBox>("results").ItemsSource=sorted;ShowPart("results",hits.Count>0);Fit();
}catch{if(g==generation&&rows.Count==0)Text("line","Lyrics unavailable");if(g==generation)Text("note","LRCLIB unavailable. Retry Search or open an LRC file.");}}
[STAThread] static void Main(string[] args){
http.DefaultRequestHeaders.UserAgent.ParseAdd("Lilt/1.0");
if(args.Length>0&&args[0]=="test"){
try{var w=new Lilt();w.Measure(new System.Windows.Size(500,800));w.Arrange(new System.Windows.Rect(w.DesiredSize));var r=Parse("[offset:100]\n[00:04.5][00:01.23]Hello\n[00:03.001]World");if(r.Count!=3||Math.Abs(r[0].t-1.13)>.001)throw new Exception("parse");
w.LoadHit(new Hit{syncedLyrics="[00:00]First\n[00:02]Second"});w.Start(3,true);w.Draw();if(w.index!=1)throw new Exception("timer");
w.song="Sample";w.artist="Demo";w.album="Original";var a=new Hit{id=1,trackName=w.song,artistName=w.artist,albumName="Edit",duration=120,syncedLyrics="a"};var b=new Hit{id=2,trackName=w.song,artistName=w.artist,albumName=w.album,duration=210,syncedLyrics="b"};var list=new List<Hit>{a,b};
if(w.Rank(list)[0]!=b)throw new Exception("album");w.duration=121;if(w.Rank(list)[0]!=a)throw new Exception("duration");
w.duration=0;w.album="";list.Reverse();if(w.Rank(list)[0]!=b)throw new Exception("unknown length");
w.Adjust(-2);if(w.index!=0||w.Now()!=3)throw new Exception("offset");
w.song="";w.artist="";
w.initial=new System.Windows.Rect(100,100,500,560);w.edges=5;w.ResizeBy(500,500);if(w.Width!=370||w.Height!=340||w.Left!=230||w.Top!=320)throw new Exception("minimum");
w.edges=10;w.ResizeBy(200,150);if(w.Width!=700||w.Height!=710)throw new Exception("grow");w.edges=0;
w.roman=true;w.LoadHit(new Hit{syncedLyrics="[00:00]मेरी दुनिया\n[00:02]तुम ही हो, my love"});w.Display(1);if(w.labels[1].Text!="tum hi ho, my love")throw new Exception(w.labels[1].Text);
w.roman=false;w.UpdateScript();if(w.index!=1||w.labels[1].Text!="तुम ही हो, my love"||w.rows[1].t!=2)throw new Exception("language");
w.LoadHit(new Hit{syncedLyrics="[00:00]A\n[00:01]B\n[00:02]C\n[00:03]D\n[00:04]E"});
foreach(int n in new[]{-1,0,1,2,3,4,2,0}){
w.Display(n);if(w.labels.Count!=(n<=0||n==4?2:3)||!w.labels.ContainsKey(n)||w.labels.Keys.Any(j=>Math.Abs(n-j)>1)||w.E<Canvas>("roll").Children.Count!=w.labels.Count)throw new Exception("Three-line layout");}
Console.WriteLine("Three-line layout, resize and Hinglish OK");if(args.Length>1)return;Console.WriteLine("Layout, timestamps, timer, ranking, offset OK");
w.auto=false;w.Dispatcher.BeginInvoke(new Action(w.Poll));var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};timer.Tick+=(sender,args2)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);
Console.WriteLine("Artwork: "+(w.cover!=null));Console.WriteLine("Session: "+(w.session!=null)+" Metadata: "+(w.song!="")+" Timeline: "+w.hasTime+" Error: "+w.E<TextBlock>("note").Text);Console.WriteLine("Tests complete");}catch(Exception e){Console.WriteLine(e);}return;}
new Application().Run(new Lilt());}
}






