using DomainTacticalPatternCompliance.main.Identifier;
using DomainTacticalPatternCompliance.main.StructureInfo;
using System.Collections.Generic;
using System.Linq;

namespace DomainTacticalPatternCompliance.main.CodeValidation
{
    internal static class OtherPatternFinder
    {
        /// <param name="info">The class being validated.</param>
        /// <param name="domainList">All registered domain models.</param>
        /// <param name="useSecondaryKinds">
        /// False for a factory METHOD: the secondary patterns of its class describe the class, not the method.
        /// </param>
        /// <typeparam name="TOwn">The pattern being validated; it is never reported as an "other" pattern.</typeparam>
        /// <returns>e.g. ["Entity (Entity stereotype with mutable state)", "Aggregate"]; empty when there are none.</returns>
        public static List<string> Find<TOwn>(ClassStructureInfo info, DomainModelList domainList, bool useSecondaryKinds = true)
            where TOwn : DomainModelStruct
        {
            var found = new Dictionary<string, string>();

            if (useSecondaryKinds)
            {
                foreach (var k in info.SecondaryKinds)
                {
                    string name = k.Kind.ToString();         
                    if (name == typeof(TOwn).Name) continue;
                    found[name] = $"{name} ({string.Join(", ", k.Evidence)})";
                }
            }

            var registered = domainList.GetDomainModel(info.ClassName);
            if (registered != null && registered.Count() > 1)
            {
                foreach (var dm in registered.Where(dm => !(dm is TOwn)))
                    found.TryAdd(dm.GetType().Name, dm.GetType().Name);
            }

            return found.Values.ToList();
        }
    }
}