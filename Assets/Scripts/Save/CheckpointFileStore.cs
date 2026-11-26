using System;
using System.IO;
using System.Text;

public static class CheckpointFileStore
{
    public const int MaxFileBytes = 2 * 1024 * 1024;

    public static bool TryRead(string path, out string json, out string error)
    {
        json = null;
        error = "";
        try
        {
            if (!File.Exists(path)) { error = "Chưa có bản lưu."; return false; }
            long length = new FileInfo(path).Length;
            if (length <= 0 || length > MaxFileBytes) { error = "Kích thước bản lưu không hợp lệ."; return false; }
            json = File.ReadAllText(path, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json)) { error = "Bản lưu trống."; return false; }
            return true;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
            || exception is ArgumentException || exception is NotSupportedException)
        {
            error = "Không đọc được bản lưu: " + exception.Message;
            return false;
        }
    }

    [Serializable]
    private sealed class CheckpointEnvelope
    {
        public string payload;
        public string sha256;
    }

    public delegate bool ValidateCandidate(GardenSaveData data, out string error);

    public static bool TryReadCheckpoint(string path, ValidateCandidate validate,
        out GardenSaveData data, out bool recovered, out string error)
    {
        data = null;
        recovered = false;
        error = "";
        foreach (string candidate in new[] { path, path + ".bak" })
        {
            if (!TryRead(candidate, out string json, out string candidateError))
            {
                if (candidate == path) error = candidateError;
                continue;
            }
            GardenSaveData parsed;
            try
            {
                var envelope = UnityEngine.JsonUtility.FromJson<CheckpointEnvelope>(json);
                if (envelope != null && (envelope.payload != null || envelope.sha256 != null))
                {
                    if (string.IsNullOrEmpty(envelope.payload) || CheckpointHash.FromText(envelope.payload) != envelope.sha256)
                    {
                        if (candidate == path) error = "Checksum bản lưu không hợp lệ.";
                        continue;
                    }
                    json = envelope.payload;
                }
                parsed = UnityEngine.JsonUtility.FromJson<GardenSaveData>(json);
            }
            catch (ArgumentException)
            {
                if (candidate == path) error = "File lưu không phải JSON hợp lệ.";
                continue;
            }
            if (!validate(parsed, out candidateError))
            {
                if (candidate == path) error = candidateError;
                continue;
            }
            data = parsed;
            recovered = candidate != path;
            error = candidateError;
            return true;
        }
        return false;
    }

    public static bool TryWrite(string path, string json, out string error, bool preserveBackup = false)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(json)) { error = "Không ghi bản lưu trống."; return false; }
        var envelope = new CheckpointEnvelope { payload = json, sha256 = CheckpointHash.FromText(json) };
        byte[] bytes = new UTF8Encoding(false).GetBytes(UnityEngine.JsonUtility.ToJson(envelope));
        if (bytes.Length > MaxFileBytes) { error = "Bản lưu quá lớn."; return false; }
        string temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temporary, path, preserveBackup ? null : path + ".bak", true);
            else File.Move(temporary, path);
            return true;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
            || exception is ArgumentException || exception is NotSupportedException)
        {
            error = "Không ghi được bản lưu: " + exception.Message;
            return false;
        }
        finally
        {
            // Chỉ xóa file tạm của chính thao tác này, giữ bản chính và .bak.
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
