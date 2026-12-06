using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PCResourceManager.Models;
namespace PCResourceManager.Services
{
    public class ProtectionService
    {
        private readonly List<FileStream> _lockedFiles = new();
        private readonly SettingsRepository _repo;
        private List<ProtectedItem> _protected;
        private static readonly string[] SystemRoots =
        {
            @"C:\Windows", @"C:\Program Files", @"C:\Program Files (x86)",
            @"C:\ProgramData", Environment.GetFolderPath(Environment.SpecialFolder.Windows)
        };
        public ProtectionService(SettingsRepository repo)
        {
            _repo = repo;
            _protected = _repo.LoadProtected();
            LockAllProtectedFiles();
        }
        private void LockAllProtectedFiles()
        {
            foreach (var item in _protected.Where(p => !p.IsFolder && File.Exists(p.Path)))
            {
                try
                {
                    var stream = new FileStream(item.Path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    _lockedFiles.Add(stream);
                }
                catch { }
            }
        }
        public void UnlockAll()
        {
            foreach (var stream in _lockedFiles)
            {
                try { stream.Close(); stream.Dispose(); } catch { }
            }
            _lockedFiles.Clear();
        }
        public bool IsProtected(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var full = Path.GetFullPath(path);
            return _protected.Any(p =>
                p.IsFolder
                    ? full.StartsWith(p.Path, StringComparison.OrdinalIgnoreCase)
                    : string.Equals(full, p.Path, StringComparison.OrdinalIgnoreCase));
        }
        public bool IsSystemPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var full = Path.GetFullPath(path);
            return SystemRoots.Any(r => !string.IsNullOrEmpty(r) &&
                full.StartsWith(r, StringComparison.OrdinalIgnoreCase));
        }
        public void Protect(string path, bool isFolder)
        {
            if (IsProtected(path)) return;
            string fullPath = Path.GetFullPath(path);
            string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
            if (fullPath.StartsWith(dataDir, StringComparison.OrdinalIgnoreCase) ||
                fullPath.StartsWith(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Запрещено защищать файлы самой программы!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _protected.Add(new ProtectedItem { Path = fullPath, IsFolder = isFolder });
            _repo.SaveProtected(_protected);
            try
            {
                if (File.Exists(path))
                {
                    var attributes = File.GetAttributes(path);
                    File.SetAttributes(path, attributes | FileAttributes.ReadOnly | FileAttributes.System);
                    var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                    _lockedFiles.Add(stream);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось заблокировать: {ex.Message}");
            }
        }
        public void Unprotect(string path)
        {
            _protected.RemoveAll(p => string.Equals(p.Path, path, StringComparison.OrdinalIgnoreCase));
            _repo.SaveProtected(_protected);
            try
            {
                if (File.Exists(path))
                {
                    var attributes = File.GetAttributes(path);
                    File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly & ~FileAttributes.System);
                    var streamToRemove = _lockedFiles.FirstOrDefault(s => s.Name.Equals(path, StringComparison.OrdinalIgnoreCase));
                    if (streamToRemove != null)
                    {
                        streamToRemove.Close();
                        streamToRemove.Dispose();
                        _lockedFiles.Remove(streamToRemove);
                    }
                }
            }
            catch { }
        }
        public IReadOnlyList<ProtectedItem> All => _protected;
        public bool CanDelete(FileInfoModel f)
        {
            if (f.IsProtected) return false;
            if (IsProtected(f.FullPath)) return false;
            if (IsSystemPath(f.FullPath)) return false;
            return true;
        }
    }
}