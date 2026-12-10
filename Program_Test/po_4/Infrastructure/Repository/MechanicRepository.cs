using System;
using System.Collections.Generic;
using VehicleService.Infrastructure.DB;

namespace VehicleService.Infrastructure.Repository;

// Intended violation C12: the repository works on plain objects and never states which
// aggregate it stores (it is meant for Mechanic).
// Intended violation C23: as a result the Mechanic aggregate is not accessed through a repository.
public class MechanicRepository
{
    private readonly SqlLiteDB _db;

    public MechanicRepository(SqlLiteDB db)
    {
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    public object? FindById(Guid id) => _db.Select(id);

    public IReadOnlyList<object> FindAll() => _db.SelectAll();

    public void Save(Guid id, object entity) => _db.Upsert(id, entity);

    public void Delete(Guid id) => _db.Delete(id);
}
