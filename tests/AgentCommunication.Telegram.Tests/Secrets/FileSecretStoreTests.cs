using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Secrets;
using AgentCommunication.Telegram.Tests.Mocks;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets;

/// <summary>Справжні файли й шифр macOS із підставним ключем, тож тести йдуть у будь-якій системі.</summary>
public sealed class FileSecretStoreTests : IDisposable
{
    private const int KeySize = 32;

    private readonly TemporaryFolder _folder = new();
    private readonly IEncryptionKeySource _keySource = Substitute.For<IEncryptionKeySource>();
    private readonly string _dataFolder;
    private readonly string _sessionPath;
    private readonly string _temporaryPath;

    public FileSecretStoreTests()
    {
        byte[] key = RandomNumberGenerator.GetBytes(KeySize);
        _keySource.GetKey().Returns(key);
        _dataFolder = Path.Combine(_folder.FolderPath, "data");
        _sessionPath = Path.Combine(_dataFolder, "telegram-session.bin");
        _temporaryPath = $"{_sessionPath}.new";
    }

    [Fact(DisplayName = "Збережена сесія читається назад, а на диску її тексту немає")]
    public void WriteSecret_WhenReadBack()
    {
        const string sessionText = "session-secret-content";
        byte[] session = Encoding.UTF8.GetBytes(sessionText);
        FileSecretStore store = CreateStore();

        store.WriteSecret(SecretKind.Session, session);
        FileSecretStore reopened = CreateStore();
        byte[]? restored = reopened.ReadSecret(SecretKind.Session);

        string content = Encoding.UTF8.GetString(File.ReadAllBytes(_sessionPath));
        Assert.Equal(session, restored);
        Assert.DoesNotContain(sessionText, content, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Повторний запис замінює файл і не лишає тимчасових")]
    public void WriteSecret_WhenAlreadyExists()
    {
        byte[] first = [1, 2, 3];
        byte[] second = [4, 5];
        FileSecretStore store = CreateStore();

        store.WriteSecret(SecretKind.Session, first);
        store.WriteSecret(SecretKind.Session, second);

        Assert.Equal(second, store.ReadSecret(SecretKind.Session));
        Assert.Single(Directory.GetFiles(_dataFolder));
    }

    [Fact(DisplayName = "Залишок перерваного запису не заважає новому")]
    public void WriteSecret_WhenTemporaryFileIsLeft()
    {
        byte[] value = [1, 2, 3];
        Directory.CreateDirectory(_dataFolder);
        File.WriteAllBytes(_temporaryPath, value);
        FileSecretStore store = CreateStore();

        store.WriteSecret(SecretKind.Session, value);

        Assert.Equal(value, store.ReadSecret(SecretKind.Session));
        Assert.Single(Directory.GetFiles(_dataFolder));
    }

    [Fact(DisplayName = "Збій посеред запису: попередня сесія лишається цілою")]
    public void WriteSecret_WhenWritingFails()
    {
        byte[] first = [1, 2, 3];
        byte[] second = [4, 5];
        FileSecretStore store = CreateStore();
        store.WriteSecret(SecretKind.Session, first);
        // Тека на місці тимчасового файла не дає його створити.
        Directory.CreateDirectory(_temporaryPath);

        Assert.ThrowsAny<Exception>(() => store.WriteSecret(SecretKind.Session, second));

        Assert.Equal(first, store.ReadSecret(SecretKind.Session));
    }

    [Fact(DisplayName = "Заміна не вдалася: тимчасовий файл із сесією прибрано")]
    public void WriteSecret_WhenReplacingFails()
    {
        byte[] value = [1];
        FileSecretStore store = CreateStore();
        // Тека на місці файла не дає його замінити.
        Directory.CreateDirectory(_sessionPath);

        Assert.ThrowsAny<Exception>(() => store.WriteSecret(SecretKind.Session, value));

        Assert.Empty(Directory.GetFiles(_dataFolder));
    }

    [Fact(DisplayName = "Видалення сесії прибирає й тимчасовий файл перерваного запису, а ключа не чіпає")]
    public void DeleteSecret_WhenTemporaryFileIsLeft()
    {
        byte[] value = [1];
        FileSecretStore store = CreateStore();
        store.WriteSecret(SecretKind.ApiKey, value);
        store.WriteSecret(SecretKind.Session, value);
        File.Copy(_sessionPath, _temporaryPath);

        store.DeleteSecret(SecretKind.Session);

        Assert.False(store.HasSecret(SecretKind.Session));
        Assert.Null(store.ReadSecret(SecretKind.Session));
        Assert.True(store.HasSecret(SecretKind.ApiKey));
        Assert.Single(Directory.GetFiles(_dataFolder));
    }

    [Fact(DisplayName = "Пошкоджений файл — зрозуміла відмова, а не порожній вхід")]
    public void ReadSession_WhenFileIsDamaged()
    {
        byte[] value = [1, 2, 3];
        FileSecretStore store = CreateStore();
        store.WriteSecret(SecretKind.Session, value);
        File.WriteAllBytes(_sessionPath, value);
        SavedLogin savedLogin = new(store);

        GatewayException exception = Assert.Throws<GatewayException>(() => savedLogin.ReadSession());

        Assert.Equal(NoticeCode.SavedLoginUnreadable, exception.Notice.Code);
    }

    [UnixFact(DisplayName = "Файл сесії й теку бачить лише власник")]
    [UnsupportedOSPlatform("windows")]
    public void WriteSecret_WhenUnix()
    {
        const UnixFileMode expectedFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        const UnixFileMode expectedFolderMode = expectedFileMode | UnixFileMode.UserExecute;
        byte[] value = [1];
        FileSecretStore store = CreateStore();

        store.WriteSecret(SecretKind.Session, value);

        Assert.Equal(expectedFileMode, File.GetUnixFileMode(_sessionPath));
        Assert.Equal(expectedFolderMode, File.GetUnixFileMode(_dataFolder));
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private FileSecretStore CreateStore()
    {
        TelegramOptions options = new() { DataFolder = _dataFolder };
        return new(new AesGcmSecretCipher(_keySource), Options.Create(options));
    }
}
