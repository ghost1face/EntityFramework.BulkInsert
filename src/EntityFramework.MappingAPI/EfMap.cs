using EntityFramework.MappingAPI.Mappings;
using System;
using System.Collections.Concurrent;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;

namespace EntityFramework.MappingAPI
{
    /// <summary>
    /// 
    /// </summary>
    internal class EfMap
    {
        /// <summary>
        /// Mappings are cached per model for the lifetime of the process. A concurrent dictionary is
        /// required, not just convenient: BulkInsert is reachable from several threads at once (any
        /// app that bulk inserts from concurrent jobs or requests), and a plain Dictionary being
        /// written on one thread while another reads it can throw or return the wrong entry. The
        /// caller then sees an unrelated failure - via MappedDataReader, which catches per entity
        /// type, that surfaces as the misleading "No table mappings provided."
        /// </summary>
        private static readonly ConcurrentDictionary<string, DbMapping> Mappings = new ConcurrentDictionary<string, DbMapping>();

        /// <summary>
        /// 
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="context"></param>
        /// <returns></returns>
        public static IEntityMap<T> Get<T>(DbContext context)
        {
            return (IEntityMap<T>)Get(context)[typeof(T)];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static IEntityMap Get(DbContext context, Type type)
        {
            return Get(context)[type];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public static IEntityMap Get(DbContext context, string typeFullName)
        {
            return Get(context)[typeFullName];
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public static DbMapping Get(DbContext context)
        {
            var cacheKey = context.GetType().FullName;

            var iDbModelCacheKeyProvider = context as IDbModelCacheKeyProvider;
            if (iDbModelCacheKeyProvider != null)
            {
                cacheKey = iDbModelCacheKeyProvider.CacheKey;
            }

            // GetOrAdd rather than TryGetValue-then-assign: two threads racing here used to corrupt
            // the cache. They may still both build a DbMapping on first use and one result is
            // discarded, which is wasteful but correct - and it keeps a failed build from being
            // cached, which a Lazy would not.
            return Mappings.GetOrAdd(cacheKey, _ => new DbMapping(context));
        }
    }
}
