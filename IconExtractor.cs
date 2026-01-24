using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace IconFinder
{
    public class IconExtractor
    {
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern int ExtractIconEx(string szFileName, int nIconIndex, IntPtr[]? phiconLarge, IntPtr[]? phiconSmall, int nIcons);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        public static List<IconInfo> ExtractIcons(string filePath)
        {
            var icons = new List<IconInfo>();

            if (!File.Exists(filePath))
                return icons;

            try
            {
                // Try to get icon count
                int iconCount = ExtractIconEx(filePath, -1, null, null, 0);
                
                if (iconCount > 0)
                {
                    IntPtr[] largeIcons = new IntPtr[iconCount];
                    IntPtr[] smallIcons = new IntPtr[iconCount];

                    int extracted = ExtractIconEx(filePath, 0, largeIcons, smallIcons, iconCount);

                    for (int i = 0; i < extracted; i++)
                    {
                        if (largeIcons[i] != IntPtr.Zero)
                        {
                            try
                            {
                                Icon icon = Icon.FromHandle(largeIcons[i]);
                                icons.Add(new IconInfo
                                {
                                    FilePath = filePath,
                                    Index = i,
                                    Icon = new Icon(icon, 32, 32), // Create a copy
                                    IconPath = $"{filePath},{i}"
                                });
                                icon.Dispose();
                            }
                            catch { }
                        }
                    }

                    // Clean up handles
                    foreach (var handle in largeIcons)
                    {
                        if (handle != IntPtr.Zero)
                            DestroyIcon(handle);
                    }
                    foreach (var handle in smallIcons)
                    {
                        if (handle != IntPtr.Zero)
                            DestroyIcon(handle);
                    }
                }
            }
            catch (Exception ex)
            {
                // Log error if needed
                System.Diagnostics.Debug.WriteLine($"Error extracting icons from {filePath}: {ex.Message}");
            }

            return icons;
        }
    }

    public class IconInfo
    {
        public string FilePath { get; set; } = string.Empty;
        public int Index { get; set; }
        public Icon? Icon { get; set; }
        public string IconPath { get; set; } = string.Empty;
        public string FileName => Path.GetFileName(FilePath);
    }
}
