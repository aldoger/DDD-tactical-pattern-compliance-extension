using DomainTacticalPatternCompliance.main.Identifier;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.StructureInfo
{
    public enum AggregateType
    {
        AGGREGATE_PART,
        AGGREGATE_ROOT
    }

    public static class AggregateTypeExtensions
    {
        public static string ToText(this AggregateType t) => t == AggregateType.AGGREGATE_ROOT ? "Root" : "Part";
    }
    public abstract class DomainModelStruct
    {
        public string Name { get; }
        public string DomainType { get; }

        protected DomainModelStruct(string name, string domainType)
        {
            Name = name;
            DomainType = domainType;
        }
    }
    public class Entity : DomainModelStruct
    {
        public ClassStructureInfo? ClassInfo;
        public Entity(string name, ClassStructureInfo classInfo)
            : base(name, "Entity")
        {
            ClassInfo = classInfo;
        }
    }
    public class ValueObject : DomainModelStruct
    {
        public ClassStructureInfo? ClassInfo;
        public ValueObject(string name, ClassStructureInfo classInfo)
            : base(name, "Value Object")
        {
            ClassInfo = classInfo;
        }
    }
    public class DomainService : DomainModelStruct
    {
        public ClassStructureInfo? ClassInfo;
        public List<DomainModelStruct> DomainModelInvolved = new List<DomainModelStruct>();
        public DomainService(string name, ClassStructureInfo? classInfo)
            : base(name, "Domain Service")
        {
            ClassInfo = classInfo;
        }
        public void AddDomainModelInvolved(DomainModelStruct domainModel)
        {
            if (!DomainModelInvolved.Contains(domainModel))
                DomainModelInvolved.Add(domainModel);
        }
    }
    public class DomainEvent : DomainModelStruct
    {
        public ClassStructureInfo? ClassInfo;
        public List<EventParticipant> Publishers { get; } = new();
        public List<EventParticipant> Subscribers { get; } = new();

        public string? Publisher => JoinNames(Publishers);

        public string? Subscriber => JoinNames(Subscribers);

        public bool HasPublisher => Publishers.Count > 0;
        public bool HasSubscriber => Subscribers.Count > 0;

        public DomainEvent(string name, ClassStructureInfo? classInfo)
            : base(name, "Domain Event")
        {
            ClassInfo = classInfo;
        }

        public void AddPublisher(EventParticipant publisher)
        {
            if (!Publishers.Contains(publisher)) Publishers.Add(publisher);
        }

        public void AddSubscriber(EventParticipant subscriber)
        {
            if (!Subscribers.Contains(subscriber)) Subscribers.Add(subscriber);
        }

        private static string? JoinNames(List<EventParticipant> participants) =>
            participants.Count == 0 ? null : string.Join(", ", participants.Select(p => p.TypeName).Distinct());
    }
    public class Factory : DomainModelStruct
    {
        public bool IsClass;
        public bool IsMethod;
        public ClassStructureInfo? ClassInfo;
        public MethodStructureInfo? MethodInfo;
        public List<string> ObjectCreatedType = new List<string>();

        // ---------------- khusus factory method (IsMethod = true) ----------------
        // Factory method = method di entity / value object berstereotype "factory".
        // ClassInfo sengaja tetap null untuk factory method; class pemiliknya ada di OwnerClassInfo,
        // supaya kode yang memakai "ClassInfo != null" sebagai tanda factory class tidak tertukar.

        /// <summary>Entity / value object pemilik method.</summary>
        public DomainModelStruct? Owner;
        public ClassStructureInfo? OwnerClassInfo;
        public string? MethodName;
        /// <summary>Tipe objek yang dikembalikan method (produk factory), mis. "OrderLine".</summary>
        public string? ProductType;
        public bool IsStaticMethod;
        /// <summary>Produk = tipe pemilik sendiri: Order.Create(...) static, atau Money.Add(...) → new Money(...).</summary>
        public bool CreatesOwnType;
        /// <summary>Objek yang dibuat yang juga domain model (entity, value object, domain event).</summary>
        public List<DomainModelStruct> CreatedDomainModels = new List<DomainModelStruct>();

        public string? OwnerName => Owner?.Name;

        public void SetOwner(DomainModelStruct owner, ClassStructureInfo ownerClass)
        {
            Owner = owner;
            OwnerClassInfo = ownerClass;
        }

        public void AddCreatedDomainModel(DomainModelStruct domainModel)
        {
            if (!CreatedDomainModels.Contains(domainModel))
                CreatedDomainModels.Add(domainModel);
        }

        public void SetClassInfo(ClassStructureInfo classInfo)
        {
            ClassInfo = classInfo;
            IsClass = true;
            IsMethod = false;
        }
        public void SetMethodInfo(MethodStructureInfo methodInfo)
        {
            MethodInfo = methodInfo;
            IsClass = false;
            IsMethod = true;
        }
        public void AddObjectCreatedType(string type)
        {
            if (!string.IsNullOrWhiteSpace(type) && !ObjectCreatedType.Contains(type))
                ObjectCreatedType.Add(type);
        }

        public Factory(string name)
            : base(name, "Factory")
        {

        }
    }
    public class Repository : DomainModelStruct
    {
        public string? AccessedType;
        public List<DomainModelStruct> AccessedDomainModels = new List<DomainModelStruct>();
        public ClassStructureInfo? ClassInfo;
        public Repository(string name, ClassStructureInfo classInfo)
            : base(name, "Repository")
        {
            ClassInfo = classInfo;
        }
        public void AddAccessedDomainModel(DomainModelStruct domainModel)
        {
            if (!AccessedDomainModels.Contains(domainModel))
                AccessedDomainModels.Add(domainModel);
        }
    }
    public class Aggregate : DomainModelStruct
    {
        public ClassStructureInfo? ClassInfo;
        public AggregateType AggregateType;

        public string? RootName;
        public void SetAggregateType(AggregateType aggregateType)
        {
            AggregateType = aggregateType;
        }
        public void SetRootName(string rootName)
        {
            RootName = rootName;
        }
        public Aggregate(string name, ClassStructureInfo classInfo)
            : base(name, "Aggregate")
        {
            ClassInfo = classInfo;
        }
    }

    public class DomainModelList
    {
        public DomainModelList() { }
        public List<DomainModelStruct> DomainModels { get; } = new List<DomainModelStruct>();
        public void AddDomainModel(DomainModelStruct domainModel)
        {
            DomainModels.Add(domainModel);
            LinkCreatedDomainModels(domainModel);
        }

        // ---------------- factory method ----------------

        public List<Factory> AddFactoryMethods(ClassStructureInfo cls)
        {
            var added = new List<Factory>();
            DomainModelStruct? owner = DomainModels.FirstOrDefault(dm =>
                (dm is Entity e && ReferenceEquals(e.ClassInfo, cls)) ||
                (dm is ValueObject v && ReferenceEquals(v.ClassInfo, cls)));
            if (owner == null) return added;

            foreach (var m in cls.Methods)
            {
                if (!m.Stereotype.Contains(MethodStereotype.Factory)) continue;
                if (DomainModels.OfType<Factory>().Any(f => f.IsMethod && ReferenceEquals(f.MethodInfo, m))) continue;

                var facts = m.Facts;
                // produk: objek baru yang dikembalikan; bila tidak diketahui, tipe kembalian (Task<T> → T)
                string product = facts?.ReturnedCreatedTypes.FirstOrDefault(t => t.Length > 0)
                                 ?? MethodFactsExtractor.ProductName(facts?.ReturnType ?? m.MethodDeclaration.ReturnType.ToString());

                var factory = new Factory(FactoryMethodName(cls.ClassName, m));
                factory.SetMethodInfo(m);
                factory.SetOwner(owner, cls);
                factory.MethodName = m.MethodName;
                factory.ProductType = product;
                factory.IsStaticMethod = facts?.IsStatic ?? false;
                factory.CreatesOwnType = product == cls.ClassName;

                // objek yang dibuat: produk lebih dulu, lalu semua objek lain yang di-new di method
                factory.AddObjectCreatedType(product);
                if (facts != null)
                    foreach (var t in facts.CreatedTypes) factory.AddObjectCreatedType(t);

                AddDomainModel(factory);   // CreatedDomainModels ikut diisi di LinkCreatedDomainModels
                added.Add(factory);
            }
            return added;
        }

        private string FactoryMethodName(string owner, MethodStructureInfo m)
        {
            string name = $"{owner}.{m.MethodName}";
            if (!ContainsDomainModel(name)) return name;

            string withArity = $"{name}/{m.MethodDeclaration.ParameterList.Parameters.Count}";
            string candidate = withArity;
            for (int i = 2; ContainsDomainModel(candidate); i++) candidate = $"{withArity}#{i}";
            return candidate;
        }

        private static bool IsCreatable(DomainModelStruct dm) => dm is Entity or ValueObject or DomainEvent;

        private void LinkCreatedDomainModels(DomainModelStruct added)
        {
            if (added is Factory { IsMethod: true } factory)
            {
                foreach (var dm in DomainModels)
                    if (IsCreatable(dm) && factory.ObjectCreatedType.Contains(dm.Name))
                        factory.AddCreatedDomainModel(dm);
            }
            else if (IsCreatable(added))
            {
                foreach (var f in DomainModels.OfType<Factory>())
                    if (f.IsMethod && f.ObjectCreatedType.Contains(added.Name))
                        f.AddCreatedDomainModel(added);
            }
        }
        public bool ConsistsOfDomainModels()
        {
            return DomainModels.Count > 0;
        }
        public bool ContainsDomainModel(string name)
        {
            return DomainModels.Any(dm => dm.Name == name);
        }
        public List<DomainModelStruct>? GetDomainModel(string name)
        {
            var domainModel = DomainModels.Where(dm => dm.Name == name).ToList();
            return domainModel;
        }
        public DomainModelStruct? GetDomainModelFirst(string name)
        {
            var domainModel = DomainModels.FirstOrDefault(dm => dm.Name == name);
            return domainModel;
        }

        public List<DomainModelStruct> GetDomainModelByType(DomainModelStruct dms)
        {
            return dms switch
            {
                Entity => Filter<Entity>(),
                ValueObject => Filter<ValueObject>(),
                DomainService => Filter<DomainService>(),
                DomainEvent => Filter<DomainEvent>(),
                Factory => Filter<Factory>(),
                Repository => Filter<Repository>(),
                Aggregate => Filter<Aggregate>(),
                null => throw new ArgumentNullException(nameof(dms)),
                _ => throw new NotSupportedException(
                                     $"Tipe {dms.GetType().Name} belum ditangani")
            };
        }

        private List<DomainModelStruct> Filter<T>() where T : DomainModelStruct
             => DomainModels.OfType<T>().Cast<DomainModelStruct>().ToList();
    }
}