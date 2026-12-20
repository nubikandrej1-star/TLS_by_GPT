using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TLS.Systems;

namespace TLS.UI
{
    /// <summary>Creates a small, independent pixel texture for every inventory item.</summary>
    internal static class InventoryIconFactory
    {
        public static Dictionary<InventoryItemKind, Texture2D> Create(GraphicsDevice device)
        {
            var result = new Dictionary<InventoryItemKind, Texture2D>();
            foreach (InventoryItemKind kind in Enum.GetValues(typeof(InventoryItemKind)))
            {
                if (kind == InventoryItemKind.None) continue;
                var pixels = new Color[16 * 16];
                for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool frame = x >= 2 && x <= 13 && y >= 2 && y <= 13;
                    bool mark = ((x * 3 + y * 5 + (int)kind * 7) % (3 + (int)kind % 4)) == 0;
                    pixels[y * 16 + x] = frame && mark ? GetColor(kind) : Color.Transparent;
                }

                // Give each item a distinctive central silhouette, not just a tinted square.
                int cx = 8, cy = 8;
                for (int y = 4; y <= 11; y++)
                for (int x = 4; x <= 11; x++)
                {
                    bool shape = kind switch
                    {
                        InventoryItemKind.Flashlight => x >= 6 && x <= 9 && y >= 5 && y <= 10,
                        InventoryItemKind.Food => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= 13,
                        InventoryItemKind.MedicalKit => Math.Abs(x - cx) <= 1 || Math.Abs(y - cy) <= 1,
                        InventoryItemKind.Battery => x >= 6 && x <= 9 && y >= 5 && y <= 11,
                        InventoryItemKind.Fuse => x == 7 || x == 8 || y == 7 || y == 8,
                        InventoryItemKind.Key => (x <= 8 && y >= 6 && y <= 9) || (x >= 8 && x <= 10 && y >= 5 && y <= 11),
                        InventoryItemKind.Tape => x >= 5 && x <= 10 && y >= 6 && y <= 10 && (x == 5 || x == 10 || y == 6 || y == 10),
                        InventoryItemKind.Headwear => y >= 6 && y <= 8 && x >= 5 && x <= 11,
                        InventoryItemKind.Jacket => x >= 5 && x <= 10 && y >= 5 && y <= 11 && (x == 5 || x == 10 || y == 5),
                        InventoryItemKind.Gloves => y >= 7 && y <= 10 && x >= 5 && x <= 10,
                        InventoryItemKind.Boots => y >= 8 && y <= 11 && x >= 5 && x <= 10,
                        _ => x == 8 || y == 8
                    };
                    if (shape) pixels[y * 16 + x] = Color.White;
                }

                var texture = new Texture2D(device, 16, 16);
                texture.SetData(pixels);
                result.Add(kind, texture);
            }
            return result;
        }

        private static Color GetColor(InventoryItemKind kind) => kind switch
        {
            InventoryItemKind.Flashlight => new Color(239, 205, 112),
            InventoryItemKind.Food => new Color(166, 188, 119),
            InventoryItemKind.MedicalKit => new Color(191, 112, 105),
            InventoryItemKind.Battery => new Color(115, 171, 145),
            InventoryItemKind.Fuse => new Color(191, 159, 104),
            InventoryItemKind.Key => new Color(195, 177, 119),
            InventoryItemKind.Tape => new Color(143, 156, 172),
            InventoryItemKind.Headwear => new Color(132, 159, 171),
            InventoryItemKind.Jacket => new Color(117, 150, 136),
            InventoryItemKind.Gloves => new Color(166, 143, 126),
            InventoryItemKind.Boots => new Color(139, 119, 103),
            _ => new Color(153, 147, 178)
        };
    }
}
