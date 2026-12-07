using System.IO;
using System.Text;
using VoidAudio.Models;
namespace VoidAudio.Services;
public static class MediaTags
{
    public static void Read(Track track)
    {
        try {
            using var file=TagLib.File.Create(track.Path);
            track.TaggedTitle=file.Tag.Title??"";track.Artist=string.Join("; ",file.Tag.Performers??[]);track.Album=file.Tag.Album??"";track.Genre=string.Join("; ",file.Tag.Genres??[]);
            if(file.Properties.Duration.TotalSeconds>0)track.DurationSeconds=file.Properties.Duration.TotalSeconds;
            track.SampleRateHz=file.Properties.AudioSampleRate;track.Channels=file.Properties.AudioChannels;track.BitDepth=file.Properties.BitsPerSample;
            return;
        } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or TagLib.CorruptFileException or TagLib.UnsupportedFormatException) { }
        if(track.Format!="MP3")return;
        try {
            using var stream=File.OpenRead(track.Path); var header=new byte[10];
            if(stream.Read(header,0,10)!=10||Encoding.ASCII.GetString(header,0,3)!="ID3"||header[3] is not (3 or 4)||(header[5]&0xC0)!=0)return;
            int length=Sync(header.AsSpan(6,4)); if(length<10||length>4*1024*1024||length>stream.Length-10)return;
            var data=new byte[length];stream.ReadExactly(data);
            for(int p=0;p+10<=data.Length;) {
                string id=Encoding.ASCII.GetString(data,p,4);if(id[0]=='\0')break;
                int n=header[3]==4?Sync(data.AsSpan(p+4,4)):System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(p+4,4));
                if(n<=0||n>data.Length-p-10)break;
                if(data[p+9]==0&&id is "TIT2" or "TPE1" or "TALB" or "TCON") {
                    var text=data.AsSpan(p+10,n);string value=text[0] switch {
                        0=>Encoding.Latin1.GetString(text[1..]), 3=>Encoding.UTF8.GetString(text[1..]),
                        1 when text.Length>=3=>text[1]==0xFE?Encoding.BigEndianUnicode.GetString(text[3..]):Encoding.Unicode.GetString(text[3..]),
                        2=>Encoding.BigEndianUnicode.GetString(text[1..]),_=>""
                    };
                    value=value.Trim('\0',' ','\uFEFF').Replace('\0',';');
                    if(id=="TIT2")track.TaggedTitle=value;else if(id=="TPE1")track.Artist=value;else if(id=="TALB")track.Album=value;else track.Genre=value;
                }
                p+=10+n;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException) { }
    }
    private static int Sync(ReadOnlySpan<byte> b)=>(b[0]&127)<<21|(b[1]&127)<<14|(b[2]&127)<<7|(b[3]&127);
}
