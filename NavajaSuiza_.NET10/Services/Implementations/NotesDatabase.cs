using SQLite;

namespace NavajaSuiza_.NET10.Services.Implementations;

public sealed class NotesDatabase
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _initialized;

    public NotesDatabase()
    {
        // Misma ruta de siempre: una actualización de la app nunca recrea el archivo.
        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "navajasuiza.db3");
        Connection = new SQLiteAsyncConnection(databasePath);
    }

    public SQLiteAsyncConnection Connection { get; }

    /// <summary>
    /// Devuelve la conexión con las tablas garantizadas. CreateTableAsync solo crea
    /// tablas faltantes o agrega columnas nuevas: no borra datos existentes.
    /// </summary>
    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_initialized)
            return Connection;

        await _gate.WaitAsync();
        try
        {
            if (!_initialized)
            {
                await Connection.CreateTableAsync<NoteEntity>();
                await Connection.CreateTableAsync<TaskGroupEntity>();
                await Connection.CreateTableAsync<TaskItemEntity>();
                _initialized = true;
            }
        }
        finally
        {
            _gate.Release();
        }

        return Connection;
    }
}
