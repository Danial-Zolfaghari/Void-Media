using System.IO;
using VoidAudio.Models;
namespace VoidAudio.Services;
public static class AudioMetadata
{
    public static void Read(Track track)
    {
        if(track.Format=="WAV"){WaveMetadata.Read(track);return;}
        if(track.Format!="MP3")return;
        try
        {
            using var stream=File.OpenRead(track.Path);var header=new byte[10];if(stream.Read(header,0,10)!=10)return;
            long offset=0;
            if(header[0]=='I'&&header[1]=='D'&&header[2]=='3')
            {
                if(header.Skip(6).Any(x=>x>=128))return;
                offset=10+((long)header[6]<<21)+((long)header[7]<<14)+((long)header[8]<<7)+header[9];
                if(header[3]==4&&(header[5]&16)!=0)offset+=10;
            }
            if(offset>=stream.Length)return;stream.Position=offset;
            var data=new byte[(int)Math.Min(65536,stream.Length-offset)];int read=stream.Read(data,0,data.Length);
            int[] full={0,32,40,48,56,64,80,96,112,128,160,192,224,256,320};
            int[] low={0,8,16,24,32,40,48,56,64,80,96,112,128,144,160};
            for(int i=0;i+4<read;i++)
            {
                if(data[i]!=255||(data[i+1]&224)!=224)continue;
                int version=(data[i+1]>>3)&3,layer=(data[i+1]>>1)&3,rateIndex=(data[i+2]>>2)&3,bitIndex=data[i+2]>>4;
                if(version==1||layer!=1||rateIndex==3||bitIndex is 0 or 15)continue;
                int sample=new[]{44100,48000,32000}[rateIndex]/(version==3?1:version==2?2:4);
                int rate=(version==3?full:low)[bitIndex];int size=(version==3?144:72)*rate*1000/sample+((data[i+2]>>1)&1);
                int next=i+size;
                if(next+3>=read||data[next]!=255||(data[next+1]&254)!=(data[i+1]&254)||(data[next+2]&12)!=(data[i+2]&12))continue;
                track.SampleRateHz=sample;track.Channels=(data[i+3]>>6)==3?1:2;return;
            }
        }
        catch(Exception e)when(e is IOException or UnauthorizedAccessException or ArgumentException){}
    }
}
