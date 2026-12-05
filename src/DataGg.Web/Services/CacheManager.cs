using DataGg.Core.Guernsey.Buses;
using DataGg.Core.Live;
using DataGg.Core.Types;
using DataGg.Database;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace DataGg.Web.Services
{
    public class CacheManager
    {
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<CacheManager> _logger;
        private readonly RootDb _rootDb;
        private readonly GuernseyDb _guernseyDb;

        public bool CacheRebuildRequested { get; private set; } = false;

        public CachableThing<DataCategoryDto[]> DataCategories { get; init; }
        public CachableThing<DataCache> DataCache { get; init; }
        private CachableThing<LiveDataCache> LiveDataCache { get; init; }

     
        public CacheManager(IMemoryCache cache, ILogger<CacheManager> logger, RootDb rootDb, GuernseyDb guernseyDb)
        {
            _memoryCache = cache;
            _logger = logger;
            _rootDb = rootDb;
            _guernseyDb = guernseyDb;   

            DataCategories = new CachableThing<DataCategoryDto[]>(nameof(DataCategories), _memoryCache, _rootDb.GetData);
            DataCache = new CachableThing<DataCache>(nameof(DataCache), _memoryCache, _guernseyDb.GetDataCache);

            LiveDataCache = new CachableThing<LiveDataCache>(nameof(LiveDataCache), _memoryCache,
                async() =>
                {
                    // TODO: Figure out good way to use the injected client
                    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

                    var airportTask = Scrape("Airport", () => new AirportScraper(client).Get());
                    var harbourTask = Scrape("Harbour", () => new HarbourScraper(client).Get());

                    var airportLatest = await airportTask;
                    var harbourLatest = await harbourTask;

                    // a board that could not be read keeps what it last showed, and never takes the other down
                    _memoryCache.TryGetValue(nameof(LiveDataCache), out LiveDataCache previous);

                    return new LiveDataCache
                    {
                        AirportArrivals = airportLatest?.Arrivals ?? previous?.AirportArrivals ?? [],
                        AirportDepartures = airportLatest?.Departures ?? previous?.AirportDepartures ?? [],
                        Harbour = harbourLatest ?? previous?.Harbour ?? []
                    };
                });
        }

        /// <summary>Runs one live scrape. A failure is logged and gives null instead of an exception.</summary>
        private async Task<T> Scrape<T>(string name, Func<Task<T>> scrape) where T : class
        {
            try
            {
                var result = await scrape();

                if (result == null)
                {
                    _logger.LogWarning("Live scrape {Scrape} returned nothing; keeping the last result", name);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Live scrape {Scrape} failed; keeping the last result", name);
                return null;
            }
        }

        public async Task<LiveDataCache> GetLiveDataCache()
        {
            while (LiveDataCache.CacheInProgress)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
            }

            var now = DateTime.UtcNow;

            if (LiveDataCache.LastCache.AddMinutes(1) < now)
            {
                await LiveDataCache.DoCache();
            }

            return await LiveDataCache.Get();
        }

        public async Task DoCache()
        {
            await CacheThings();
            CacheRebuildRequested = false;
        }

        internal void ExecuteAsyncStopped()
        {
            _logger.LogError("Cache Critical Error: ExecuteAsyncStopped");
        }

        public async Task CacheThings()
        {
            //await _rootDb.InsertAllDataJson();

            try
            {
                await DataCategories.DoCache();
                await DataCache.DoCache();
                await LiveDataCache.DoCache();

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cache Critical Error: CacheThings");
            }

        }

        public void RequestCacheRebuild()
        {
            CacheRebuildRequested = true;
        }
    }

    public class CachableThing<T> where T : class
    {
        public CachableThing(string cacheKey, IMemoryCache memoryCache, Func<Task<T>> getter)
        {
            _cacheKey = cacheKey;
            _memoryCache = memoryCache;
            _getter = getter;
        }

        public event Action Refreshed;

        private readonly string _cacheKey;
        private readonly IMemoryCache _memoryCache;
        private readonly Func<Task<T>> _getter;

        public DateTime LastCache { get; private set; } = DateTime.UtcNow;
        public bool CacheInProgress { get; private set; } = false;
        public bool IsCached => _memoryCache.TryGetValue(_cacheKey, out T items);
        public string Name { get { return _cacheKey; } }

        public async Task<T> Get()
        {

            T items;

            if (!_memoryCache.TryGetValue(_cacheKey, out items) && !CacheInProgress)
            {
                await DoCache();
            }

            while (!_memoryCache.TryGetValue(_cacheKey, out items))
            {
                await Task.Delay(100);
            }

            return items;
        }

        public async Task DoCache()
        {
            CacheInProgress = true;
            try
            {

                var dataToCache = await _getter.Invoke();
                _memoryCache.Set(_cacheKey, dataToCache);
                LastCache = DateTime.UtcNow;
            }
            finally
            {
                CacheInProgress = false;        
                Refreshed?.Invoke();
            }

        }
    }
}
