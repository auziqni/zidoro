using System.IO;
using System.Text;

namespace zidoro;

public sealed class LastProjectStore
{
    private readonly string _directoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "zidoro");

    private string FilePath => Path.Combine(_directoryPath, "last-project.txt");

    public string Load()
    {
        try
        {
            return File.ReadAllText(FilePath, Encoding.UTF8);
        }
        catch (FileNotFoundException)
        {
            return string.Empty;
        }
        catch (DirectoryNotFoundException)
        {
            return string.Empty;
        }
    }

    public void Save(string projectName)
    {
        Directory.CreateDirectory(_directoryPath);

        string temporaryPath = Path.Combine(_directoryPath, "last-project.tmp");
        File.WriteAllText(temporaryPath, projectName, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(temporaryPath, FilePath, overwrite: true);
    }
}
