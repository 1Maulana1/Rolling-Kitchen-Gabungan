using UnityEngine;

namespace RollingKitchenParhan.Data
{
    /// <summary>Marks a string field as a content ID; the Inspector shows a dropdown from GameIds.</summary>
    public class GameIdAttribute : PropertyAttribute { }

    /// <summary>
    /// Base class for every content asset: a stable ID plus a display name.
    /// In the Editor it warns about empty IDs, wrong prefixes, IDs missing from
    /// GameIds, and two assets of the same type sharing one ID.
    /// </summary>
    public abstract class GameDataAsset : ScriptableObject
    {
        [SerializeField, GameId] private string id;
        [SerializeField] private string displayName;

        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? id : displayName;
        public abstract GameIdCategory Category { get; }

        public override string ToString() => $"{id} ({DisplayName})";

#if UNITY_EDITOR
        protected virtual void OnValidate()
        {
            if (id != null) id = id.Trim().ToUpperInvariant();

            if (string.IsNullOrEmpty(id))
            {
                Warn("has no ID.");
                return;
            }

            string prefix = GameIds.Prefix(Category);
            if (!id.StartsWith(prefix))
                Warn($"ID '{id}' should start with '{prefix}'.");
            else if (!GameIds.IsRegistered(Category, id))
                Warn($"ID '{id}' is not listed in GameIds.{Category}. Add it there to avoid typos.");

            // Duplicate check against other assets of the same type. Deferred because
            // AssetDatabase must not be queried while assets are being imported.
            UnityEditor.EditorApplication.delayCall += CheckDuplicateIds;
        }

        private void CheckDuplicateIds()
        {
            if (this == null || string.IsNullOrEmpty(id)) return;
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:" + GetType().Name))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var other = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDataAsset>(path);
                if (other != null && other != this && other.id == id)
                    Warn($"shares ID '{id}' with '{path}'. IDs must be unique.");
            }
        }

        protected void Warn(string message)
        {
            Debug.LogWarning($"[{GetType().Name}] '{name}' {message}", this);
        }
#endif
    }
}
