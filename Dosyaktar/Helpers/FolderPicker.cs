using System.IO;
using System.Windows;
using Microsoft.Win32;
using Dosyaktar.Localization;

namespace Dosyaktar.Helpers
{
    /// <summary>
    /// WPF klasör seçici — Windows'un modern OpenFolderDialog'u üzerinden çalışır.
    /// </summary>
    public static class FolderPicker
    {
        /// <summary>
        /// Klasör seçim diyalogunu gösterir. Seçilen yolu döndürür, iptal edilirse null.
        /// Hatalar çağırana bırakılır; sessizce yutulup "iptal" gibi görünmez.
        /// </summary>
        public static string? ShowDialog(Window? owner, string? title = null, string? initialDirectory = null)
        {
            var dialog = new OpenFolderDialog
            {
                Title = title ?? Loc.S("Klasör Seç")
            };

            if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
                dialog.InitialDirectory = initialDirectory;

            bool? ok = owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
            return ok == true ? dialog.FolderName : null;
        }
    }
}
