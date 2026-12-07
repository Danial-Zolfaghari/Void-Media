using System.IO;
using System.Text.Json;
namespace VoidAudio.Services;
public static class DataPaths
{
    public static string Root => Environment.GetEnvironmentVariable("VOID_DATA_DIR") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "VOIDMedia");
    public static void MigrateLegacy()
    {
        if(Environment.GetEnvironmentVariable("VOID_DATA_DIR")!=null)return;
        Migrate(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VOIDAudio"),Root);
    }
    public static void Migrate(string legacy,string destination)
    {
        string oldFile=Path.Combine(legacy,"library.json"), newFile=Path.Combine(destination,"library.json");
        if(File.Exists(newFile)||!File.Exists(oldFile))return;
        // Validate before copying; never replace a library already in the new location.
        using var json=JsonDocument.Parse(File.ReadAllText(oldFile));
        Directory.CreateDirectory(destination);
        string temp=Path.Combine(destination,"migration-"+Guid.NewGuid().ToString("N")+".tmp");
        File.Copy(oldFile,temp);File.Move(temp,newFile,false);
        string oldArt=Path.Combine(legacy,"Thumbnails");
        if(!Directory.Exists(oldArt))return;
        try {
            string newArt=Path.Combine(destination,"Thumbnails");Directory.CreateDirectory(newArt);
            foreach(string file in Directory.EnumerateFiles(oldArt,"*.png")) {string target=Path.Combine(newArt,Path.GetFileName(file));if(!File.Exists(target))File.Copy(file,target);}
        } catch(IOException) { /* Artwork can be regenerated without risking library data. */ }
          catch(UnauthorizedAccessException) { }
    }
}
