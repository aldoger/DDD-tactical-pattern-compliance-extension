using System;
using System.Collections.Generic;
using System.Linq;

namespace VehicleService.Infrastructure.DB;

// Untyped table-like store: one instance per stored type, rows keyed by Guid.
public class SqlLiteDB
{
    private readonly Type _objectType;
    private readonly Dictionary<Guid, object> _rows = new();

    public SqlLiteDB(Type objectType)
    {
        _objectType = objectType ?? throw new ArgumentNullException(nameof(objectType));
    }

    public void Upsert(Guid key, object row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (!_objectType.IsInstanceOfType(row))
            throw new ArgumentException($"Expected {_objectType.Name} but got {row.GetType().Name}.", nameof(row));
        _rows[key] = row;
    }

    public object? Select(Guid key) => _rows.TryGetValue(key, out var row) ? row : null;

    public IReadOnlyList<object> SelectAll() => _rows.Values.ToList();

    public bool Delete(Guid key) => _rows.Remove(key);
}
