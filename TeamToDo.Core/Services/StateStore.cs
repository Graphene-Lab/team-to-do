using System.Text;
using TeamToDo.Core.Protocol;

namespace TeamToDo.Core.Services;

/// <summary>Persistence of the application state.</summary>
public interface IStateStore
{
    TeamToDoState Load();
    void Save(TeamToDoState state);
}

/// <summary>In-memory store, used by the self-check and by the preview of the application.</summary>
public sealed class MemoryStateStore : IStateStore
{
    private string _json;

    public TeamToDoState Load() => string.IsNullOrEmpty(_json)
        ? new TeamToDoState()
        : ProtocolJson.Deserialize<TeamToDoState>(_json) ?? new TeamToDoState();

    public void Save(TeamToDoState state) => _json = ProtocolJson.Serialize(state);
}

/// <summary>JSON store on the file system, written atomically.</summary>
public sealed class JsonStateStore : IStateStore
{
    private readonly string _path;
    private readonly object _gate = new();

    public JsonStateStore(string path)
    {
        _path = path;
    }

    public string Path => _path;

    public TeamToDoState Load()
    {
        lock (_gate)
        {
            try
            {
                if (!File.Exists(_path))
                    return new TeamToDoState();
                var json = File.ReadAllText(_path, Encoding.UTF8);
                return ProtocolJson.Deserialize<TeamToDoState>(json) ?? new TeamToDoState();
            }
            catch (Exception)
            {
                return new TeamToDoState();
            }
        }
    }

    public void Save(TeamToDoState state)
    {
        lock (_gate)
        {
            var directory = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);
            var json = ProtocolJson.Serialize(state);
            var temp = _path + ".tmp";
            File.WriteAllText(temp, json, Encoding.UTF8);
            if (File.Exists(_path))
                File.Replace(temp, _path, null);
            else
                File.Move(temp, _path);
        }
    }
}
