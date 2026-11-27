using System;
using System.Diagnostics;
using GameArch.Utilities;
using UnityEngine;
#if GAMEARCH_ADDRESSABLES
using UnityEngine.AddressableAssets;
#endif
#if GAMEARCH_UNITASK
using Cysharp.Threading.Tasks;
#endif

namespace GameArch.MasterMemory
{
    /// <summary>
    /// Base runtime service for loading and accessing a generated MasterMemory MemoryDatabase.
    /// Inherit this in your project with your generated MemoryDatabase type:
    ///   public class GameDataManager : MasterMemoryDataService&lt;MemoryDatabase&gt;
    /// </summary>
    public abstract class MasterMemoryDataService<TDatabase> : IDisposable where TDatabase : class
    {
        public TDatabase Database { get; private set; }
        public bool IsLoaded => Database != null;

        protected virtual string DefaultDatabaseAddress => "MasterDatabase";

        /// <summary>
        /// Instantiate your project's generated MemoryDatabase (e.g. return new MemoryDatabase(databaseBytes);).
        /// </summary>
        protected abstract TDatabase CreateDatabase(byte[] databaseBytes);

        /// <summary>
        /// Optional hook executed in Editor / Development builds to run MemoryDatabase.Validate().
        /// </summary>
        protected virtual void ValidateDatabase(TDatabase database)
        {
        }

        /// <summary>
        /// Optional hook called synchronously after Database is created.
        /// </summary>
        protected virtual void OnPostLoad()
        {
        }

#if GAMEARCH_UNITASK
        /// <summary>
        /// Optional async hook called after Database is created (e.g., building derived lookup caches).
        /// </summary>
        protected virtual UniTask OnPostLoadAsync() => UniTask.CompletedTask;
#endif

        public void LoadFromBytes(byte[] databaseBytes)
        {
            if (databaseBytes == null || databaseBytes.Length == 0)
                throw new ArgumentException("MasterMemory database bytes cannot be null or empty.", nameof(databaseBytes));

            var sw = Stopwatch.StartNew();
            Database = CreateDatabase(databaseBytes);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ValidateDatabase(Database);
#endif
            OnPostLoad();
            CoreLogger.Log($"[MasterMemoryDataService] Loaded {typeof(TDatabase).Name} ({databaseBytes.Length} bytes) in {sw.ElapsedMilliseconds} ms.");
        }

        public void LoadFromTextAsset(TextAsset databaseAsset)
        {
            if (databaseAsset == null)
                throw new ArgumentNullException(nameof(databaseAsset));

            LoadFromBytes(databaseAsset.bytes);
        }

#if GAMEARCH_ADDRESSABLES && GAMEARCH_UNITASK
        public async UniTask LoadFromAddressablesAsync(string address = null)
        {
            string key = string.IsNullOrEmpty(address) ? DefaultDatabaseAddress : address;
            var sw = Stopwatch.StartNew();

            var handle = Addressables.LoadAssetAsync<TextAsset>(key);
            try
            {
                TextAsset asset = await handle;
                if (asset == null)
                {
                    CoreLogger.LogError($"[MasterMemoryDataService] Failed to load MasterMemory TextAsset at address '{key}'.");
                    return;
                }

                byte[] bytes = asset.bytes;
                Database = await UniTask.RunOnThreadPool(() => CreateDatabase(bytes));
                await UniTask.SwitchToMainThread();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
                ValidateDatabase(Database);
#endif
                OnPostLoad();
                await OnPostLoadAsync();

                CoreLogger.Log($"[MasterMemoryDataService] Loaded '{key}' ({bytes.Length} bytes) in {sw.ElapsedMilliseconds} ms.");
            }
            finally
            {
                if (handle.IsValid())
                    Addressables.Release(handle);
            }
        }
#endif

        public virtual void Dispose()
        {
            Database = null;
        }
    }
}
