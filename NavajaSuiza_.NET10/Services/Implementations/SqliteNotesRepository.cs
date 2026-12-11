using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza_.NET10.Services.Implementations;

public class SqliteNotesRepository : INotesRepository
{
    private readonly NotesDatabase _database;

    public SqliteNotesRepository(NotesDatabase database)
    {
        _database = database;
    }

    public async Task<List<Note>> GetAllAsync()
    {
        var database = await _database.GetConnectionAsync();
        var entities = await database.Table<NoteEntity>().ToListAsync();
        return entities.Select(FromEntity).ToList();
    }

    public async Task<Note?> GetByIdAsync(int id)
    {
        var database = await _database.GetConnectionAsync();
        var entity = await database.FindAsync<NoteEntity>(id);
        return entity is null ? null : FromEntity(entity);
    }

    public async Task<int> SaveAsync(Note note)
    {
        var database = await _database.GetConnectionAsync();
        var entity = ToEntity(note);

        if (note.Id == 0)
        {
            await database.InsertAsync(entity);
            return entity.Id;
        }

        await database.UpdateAsync(entity);
        return entity.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var database = await _database.GetConnectionAsync();
        await database.DeleteAsync<NoteEntity>(id);
    }

    private static NoteEntity ToEntity(Note note) => new()
    {
        Id = note.Id,
        Title = note.Title,
        Content = note.Content,
        CreatedAt = note.CreatedAt,
        ReminderAt = note.ReminderAt
    };

    private static Note FromEntity(NoteEntity entity) => new()
    {
        Id = entity.Id,
        Title = entity.Title,
        Content = entity.Content,
        CreatedAt = entity.CreatedAt,
        ReminderAt = entity.ReminderAt
    };
}
