using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

// 로비에서 열고 매니저가 사라질 때 닫는다. 같은 프로필을 연 두 실행본의 쓰기를 막는다.
internal sealed class UserProgressFile : IDisposable
{
    private const int SchemaVersion = UserProgress.InventoryVersion;
    private readonly string path;
    private readonly IReadOnlyDictionary<string, QuestLetter> letters;
    private FileStream sessionLock;
    private XElement lastSaved;
    private long revision;
    private bool primaryValid;

    internal bool HasProgress => lastSaved != null;
    internal bool NeedsReset { get; private set; }
    internal bool Blocked { get; private set; }
    internal string Notice { get; private set; }

    internal UserProgressFile(string _directory, IReadOnlyList<QuestLetter> _letters)
    {
        path = Path.Combine(_directory, "user-progress.xml");
        letters = _letters.ToDictionary(_letter => _letter.Id);
    }

    internal bool ContainsLetter(string _id)
    {
        return letters.ContainsKey(_id);
    }

    internal UserProgress Open()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            sessionLock = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
            UserProgress primary = Read(path, out bool damaged);
            if (primary != null)
            {
                primaryValid = true;
                return primary;
            }
            UserProgress backup = Read(path + ".bak", out bool backupDamaged);
            if (backup != null)
            {
                Notice = $"백업 복구 · 저장 {revision}회차";
                return backup;
            }
            NeedsReset = damaged || backupDamaged;
            if (NeedsReset)
            {
                Notice = "저장 복구 실패 · 새 게임 시작?";
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is NotSupportedException)
        {
            Blocked = true;
            Notice = error switch
            {
                NotSupportedException => "더 최신 게임 버전으로 만든 저장입니다.",
                UnauthorizedAccessException => "저장 폴더 접근 권한을 확인해 주세요.",
                _ => "저장을 열 수 없습니다. 다른 실행 창과 저장 장치를 확인해 주세요."
            };
        }
        return null;
    }

    private UserProgress Read(string _path, out bool _damaged)
    {
        _damaged = false;
        try
        {
            using FileStream input = File.OpenRead(_path);
            XElement root = ReadDocument(input);
            UserProgress result = Decode(root, out long number);
            revision = number;
            lastSaved = root.Element("user");
            return result;
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (Exception error) when (IsInvalid(error))
        {
            _damaged = true;
            return null;
        }
    }

    private static XElement ReadDocument(Stream _input)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreWhitespace = true,
            MaxCharactersInDocument = 16 * 1024 * 1024
        };
        using XmlReader reader = XmlReader.Create(_input, settings);
        return XElement.Load(reader);
    }

    private UserProgress Decode(XElement _root, out long _revision)
    {
        UserProgress.Require(_root.Name == "progress", "파일 헤더");
        int version = (int)_root.Attribute("schemaVersion");
        if (version > SchemaVersion)
        {
            throw new NotSupportedException("더 최신 게임 버전으로 만든 저장입니다.");
        }
        _revision = (long)_root.Attribute("revision");
        UserProgress.Require(version >= 1 && _revision > 0 && _revision < long.MaxValue, "저장 버전 또는 회차");
        return UserProgress.Decode(_root.Elements("user").Single(), letters, version);
    }

    private static bool IsInvalid(Exception _error)
    {
        return _error is InvalidDataException || _error is XmlException || _error is FormatException || _error is OverflowException || _error is ArgumentException || _error is InvalidOperationException;
    }

    internal void ConfirmReset()
    {
        if (!NeedsReset)
        {
            return;
        }
        // 확인한 경우에도 손상본을 보존해 수동 복구할 수 있도록 한다.
        string suffix = ".damaged-" + Guid.NewGuid().ToString("N");
        foreach (string existing in new[] { path, path + ".bak" })
        {
            if (File.Exists(existing))
            {
                File.Move(existing, existing + suffix);
            }
        }
        NeedsReset = false;
        Notice = null;
    }

    internal void Save(UserProgress _progress)
    {
        if (Blocked || NeedsReset || sessionLock == null)
        {
            return;
        }
        XElement snapshot = _progress.Encode();
        if (XNode.DeepEquals(snapshot, lastSaved))
        {
            return;
        }
        long next = checked(revision + 1);
        XElement document = new XElement("progress", new XAttribute("schemaVersion", SchemaVersion), new XAttribute("revision", next), snapshot);
        string temporary = path + ".tmp";
        using (FileStream output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            document.Save(output);
            output.Flush(true);
        }
        using (FileStream input = File.OpenRead(temporary))
        {
            XElement written = ReadDocument(input);
            Decode(written, out long number);
            UserProgress.Require(number == next && XNode.DeepEquals(snapshot, written.Element("user")), "기록 검증");
        }
        if (File.Exists(path))
        {
            File.Replace(temporary, path, primaryValid ? path + ".bak" : null);
        }
        else
        {
            File.Move(temporary, path);
        }
        primaryValid = true;
        lastSaved = snapshot;
        revision = next;
    }

    public void Dispose()
    {
        sessionLock?.Dispose();
        sessionLock = null;
    }
}
