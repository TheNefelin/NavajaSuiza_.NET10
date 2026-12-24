using System.Security.Cryptography;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
using Android.OS;
using Android.Security;
using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

/// <summary>
/// Envuelve la clave de datos 2FA con una clave AES-256 no exportable de Android Keystore,
/// autorizada solo tras autenticación fuerte (Clase 3) o credencial de pantalla (API 30+).
/// </summary>
public sealed class KeystoreKeyCipher : IKeystoreKeyCipher
{
#if ANDROID
    private const string KeyStoreName = "AndroidKeyStore";
    private const string Alias = "navaja_vault_key";
    private const int ValiditySeconds = 60;
    private const int NonceSize = 12;
    private const int TagBits = 128;
    private const string Transformation =
        KeyProperties.KeyAlgorithmAes + "/" + KeyProperties.BlockModeGcm + "/" + KeyProperties.EncryptionPaddingNone;
#endif

    public Task<bool> IsAvailableAsync()
    {
#if ANDROID
        return Task.FromResult(true);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<string?> WrapAsync(byte[] key)
    {
#if ANDROID
        try
        {
            var cipher = Cipher.GetInstance(Transformation)!;
            var secretKey = GetOrCreateKey();
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            cipher.Init(Javax.Crypto.CipherMode.EncryptMode, secretKey, new GCMParameterSpec(TagBits, nonce));
            var encrypted = cipher.DoFinal(key);
            var payload = new byte[NonceSize + encrypted.Length];
            Buffer.BlockCopy(nonce, 0, payload, 0, NonceSize);
            Buffer.BlockCopy(encrypted, 0, payload, NonceSize, encrypted.Length);
            return Task.FromResult<string?>(Convert.ToBase64String(payload));
        }
        catch (KeyPermanentlyInvalidatedException)
        {
            DeleteKey();
            return Task.FromResult<string?>(null);
        }
        catch (Exception)
        {
            return Task.FromResult<string?>(null);
        }
#else
        return Task.FromResult<string?>(null);
#endif
    }

    public Task<byte[]?> UnwrapAsync(string payload)
    {
#if ANDROID
        try
        {
            var raw = Convert.FromBase64String(payload);
            if (raw.Length < NonceSize + TagBits / 8)
                return Task.FromResult<byte[]?>(null);

            var store = KeyStore.GetInstance(KeyStoreName);
            store.Load(null);
            var storedKey = store.GetKey(Alias, null);
            if (storedKey is null)
                return Task.FromResult<byte[]?>(null);

            var nonce = new byte[NonceSize];
            var encrypted = new byte[raw.Length - NonceSize];
            Buffer.BlockCopy(raw, 0, nonce, 0, NonceSize);
            Buffer.BlockCopy(raw, NonceSize, encrypted, 0, encrypted.Length);

            var cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(Javax.Crypto.CipherMode.DecryptMode, storedKey, new GCMParameterSpec(TagBits, nonce));
            return Task.FromResult<byte[]?>(cipher.DoFinal(encrypted));
        }
        catch (KeyPermanentlyInvalidatedException)
        {
            DeleteKey();
            return Task.FromResult<byte[]?>(null);
        }
        catch (Exception)
        {
            return Task.FromResult<byte[]?>(null);
        }
#else
        return Task.FromResult<byte[]?>(null);
#endif
    }

#if ANDROID
    private static Java.Security.IKey GetOrCreateKey()
    {
        var store = KeyStore.GetInstance(KeyStoreName);
        store.Load(null);
        var existing = store.GetKey(Alias, null);
        if (existing is not null)
            return existing;

        var builder = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes(KeyProperties.BlockModeGcm)
            .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)
            .SetKeySize(256)
            .SetUserAuthenticationRequired(true)
            .SetInvalidatedByBiometricEnrollment(true);

        // API 30+: biometría fuerte o credencial de pantalla; antes, cualquier auth del keyguard.
        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            var authType = (int)KeyPropertiesAuthType.BiometricStrong | (int)KeyPropertiesAuthType.DeviceCredential;
            builder.SetUserAuthenticationParameters(ValiditySeconds, authType);
        }
        else
        {
            builder.SetUserAuthenticationValidityDurationSeconds(ValiditySeconds);
        }

        var generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, KeyStoreName)!;
        generator.Init(builder.Build());
        generator.GenerateKey();

        var generated = store.GetKey(Alias, null);
        if (generated is null)
            throw new InvalidOperationException("La clave del Keystore no se pudo generar.");
        return generated;
    }

    private static void DeleteKey()
    {
        try
        {
            var store = KeyStore.GetInstance(KeyStoreName);
            store.Load(null);
            store.DeleteEntry(Alias);
        }
        catch (Exception)
        {
            // El Keystore puede rechazar el borrado; el siguiente intento lo reportará.
        }
    }
#endif
}
