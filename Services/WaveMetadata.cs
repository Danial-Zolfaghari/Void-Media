using System.IO;
using System.Text;
using VoidAudio.Models;
namespace VoidAudio.Services;
public static class WaveMetadata
{
    public static void Read(Track track)
    {
        if(track.Format!="WAV")return;
        try {
            using var stream=File.OpenRead(track.Path);using var r=new BinaryReader(stream);
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="RIFF")return;r.ReadUInt32();
            if(Encoding.ASCII.GetString(r.ReadBytes(4))!="WAVE")return;
            uint byteRate=0;
            while(stream.Position+8<=stream.Length) {
                var id=Encoding.ASCII.GetString(r.ReadBytes(4));uint length=r.ReadUInt32();long end=stream.Position+length;
                if(end>stream.Length)return;
                if(id=="fmt "&&length>=16){r.ReadUInt16();track.Channels=r.ReadUInt16();track.SampleRateHz=(int)r.ReadUInt32();byteRate=r.ReadUInt32();r.ReadUInt16();track.BitDepth=r.ReadUInt16();}
                else if(id=="data"&&byteRate>0)track.DurationSeconds=(double)length/byteRate;
                stream.Position=Math.Min(stream.Length,end+(length%2));
            }
        } catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException) { }
    }
}
