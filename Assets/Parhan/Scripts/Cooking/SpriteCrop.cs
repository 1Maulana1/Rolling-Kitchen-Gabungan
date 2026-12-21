using System.Collections.Generic;
using UnityEngine;

namespace RollingKitchenParhan.Cooking
{
    /// <summary>
    /// UI icons from full-frame layer sprites (426x240 with the prop in one corner) would be
    /// mostly empty. Tight() returns a cached copy cropped to the sprite's trimmed area, which
    /// Unity already computes (textureRect), so no Read/Write import flag is needed.
    /// </summary>
    public static class SpriteCrop
    {
        private static readonly Dictionary<Sprite, Sprite> Cache = new Dictionary<Sprite, Sprite>();

        public static Sprite Tight(Sprite source)
        {
            if (source == null) return null;
            if (Cache.TryGetValue(source, out Sprite cached) && cached != null) return cached;

            Rect trimmed = source.textureRect;
            Sprite result = source;
            if (trimmed.width + 0.5f < source.rect.width || trimmed.height + 0.5f < source.rect.height)
            {
                result = Sprite.Create(source.texture, trimmed, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                result.name = source.name + "_icon";
            }
            Cache[source] = result;
            return result;
        }
    }
}
