namespace VoidAudio.Services;
public static class MediaFormats
{
    public static readonly HashSet<string> Video=new(StringComparer.OrdinalIgnoreCase){".mp4",".m4v",".wmv",".mkv",".avi",".mov",".webm",".flv",".mpeg",".mpg",".m2v",".ts",".mts",".m2ts",".3gp",".3g2",".vob",".ogv",".divx",".asf",".rm",".rmvb"};
    public static readonly HashSet<string> All=new(Video,StringComparer.OrdinalIgnoreCase);
    static MediaFormats(){All.UnionWith(new[]{".mp3",".wav",".wma",".flac",".ogg",".opus",".m4a",".aac",".aiff",".aif",".alac",".ape",".ac3",".dts",".amr",".au",".mka",".mp2",".a52"});}
    public static string Filter=>"Audio and video|"+string.Join(";",All.Order().Select(x=>"*"+x))+"|All files|*.*";
}
