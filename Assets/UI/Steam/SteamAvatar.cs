using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

namespace UI
{
    /// <summary>Steam avatars kept in memory. Returns null while Steam downloads them.</summary>
    public static class SteamAvatar
    {
        private static readonly Dictionary<int, Texture2D> cache = new Dictionary<int, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => cache.Clear();

        public static Texture2D Get(ulong steamId)
        {
            if (steamId == 0) return null;

            int image = SteamFriends.GetMediumFriendAvatar(new CSteamID(steamId));
            if (image <= 0) return null;
            if (cache.TryGetValue(image, out Texture2D texture)) return texture;
            if (!SteamUtils.GetImageSize(image, out uint width, out uint height)) return null;

            int stride = (int)width * 4;
            var pixels = new byte[stride * (int)height];
            if (!SteamUtils.GetImageRGBA(image, pixels, pixels.Length)) return null;

            // Steam returns the rows from top to bottom and Unity expects them the other way around.
            var flipped = new byte[pixels.Length];
            for (int y = 0; y < height; y++) Buffer.BlockCopy(pixels, y * stride, flipped, ((int)height - 1 - y) * stride, stride);

            texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(flipped);
            texture.Apply();
            return cache[image] = texture;
        }
    }
}
