using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
using Android.Security;
using Android.Security.Keystore;
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

/// <summary>Autentica el acceso biométrico y descifra envolturas de datos de versiones anteriores.</summary>
public sealed class KeystoreKeyCipher : IKeystoreKeyCipher
{
#if ANDROID
    private const string KeyStoreName = "AndroidKeyStore";
    private const string Alias = "navaja_vault_key";
    private const int NonceSize = 12;
    private const int TagBits = 128;
    private const string Transformation =
        KeyProperties.KeyAlgorithmAes + "/" + KeyProperties.BlockModeGcm + "/" + KeyProperties.EncryptionPaddingNone;
#endif

    private readonly ILogger<KeystoreKeyCipher> _logger;

    public KeystoreKeyCipher(ILogger<KeystoreKeyCipher> logger) => _logger = logger;

    public Task<bool> AuthenticateAsync(
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar")
    {
#if ANDROID
        return AuthenticateAndroidAsync(promptTitle, cancelText);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<byte[]?> UnwrapAsync(
        string payload,
        string promptTitle = "Autenticación biométrica",
        string cancelText = "Cancelar")
    {
#if ANDROID
        return UnwrapAndroidAsync(payload, promptTitle, cancelText);
#else
        return Task.FromResult<byte[]?>(null);
#endif
    }

#if ANDROID
    private async Task<bool> AuthenticateAndroidAsync(string promptTitle, string cancelText)
    {
        try
        {
            return await AuthenticateUserAsync(promptTitle, cancelText);
        }
        catch (System.OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo autenticar el acceso biométrico.");
            return false;
        }
    }

    private async Task<byte[]?> UnwrapAndroidAsync(string payload, string promptTitle, string cancelText)
    {
        try
        {
            var raw = Convert.FromBase64String(payload);
            if (raw.Length < NonceSize + TagBits / 8)
                return null;

            var store = KeyStore.GetInstance(KeyStoreName)!;
            store.Load(null);
            var storedKey = store.GetKey(Alias, null);
            if (storedKey is null)
                return null;

            var nonce = new byte[NonceSize];
            var encrypted = new byte[raw.Length - NonceSize];
            Buffer.BlockCopy(raw, 0, nonce, 0, NonceSize);
            Buffer.BlockCopy(raw, NonceSize, encrypted, 0, encrypted.Length);

            var cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(Javax.Crypto.CipherMode.DecryptMode, storedKey, new GCMParameterSpec(TagBits, nonce));
            var authenticatedCipher = await AuthenticateCipherAsync(cipher, promptTitle, cancelText);
            return authenticatedCipher.DoFinal(encrypted)
                ?? throw new InvalidOperationException("El Keystore no devolvió datos descifrados.");
        }
        catch (System.OperationCanceledException)
        {
            throw;
        }
        catch (KeyPermanentlyInvalidatedException ex)
        {
            _logger.LogWarning(ex, "La clave biométrica heredada del Keystore fue invalidada.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo desenvolver la clave de datos con biometría.");
            return null;
        }
    }

    private static Task<bool> AuthenticateUserAsync(string promptTitle, string cancelText)
    {
        if (Platform.CurrentActivity is not FragmentActivity activity)
            throw new InvalidOperationException("No hay una actividad Android disponible para autenticar.");

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var prompt = new BiometricPrompt(
            activity,
            ContextCompat.GetMainExecutor(activity)!,
            new BooleanPromptCallback(completion));
        var promptInfo = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle(promptTitle)
            .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricWeak)
            .SetNegativeButtonText(cancelText)
            .Build();

        prompt.Authenticate(promptInfo);
        return completion.Task;
    }

    private static Task<Cipher> AuthenticateCipherAsync(Cipher cipher, string promptTitle, string cancelText)
    {
        if (Platform.CurrentActivity is not FragmentActivity activity)
            throw new InvalidOperationException("No hay una actividad Android disponible para autenticar.");

        var completion = new TaskCompletionSource<Cipher>(TaskCreationOptions.RunContinuationsAsynchronously);
        var prompt = new BiometricPrompt(
            activity,
            ContextCompat.GetMainExecutor(activity)!,
            new CipherPromptCallback(completion));
        var promptInfo = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle(promptTitle)
            .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricStrong)
            .SetNegativeButtonText(cancelText)
            .Build();

        prompt.Authenticate(promptInfo, new BiometricPrompt.CryptoObject(cipher));
        return completion.Task;
    }

    private sealed class BooleanPromptCallback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<bool> _completion;

        public BooleanPromptCallback(TaskCompletionSource<bool> completion) => _completion = completion;

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result) =>
            _completion.TrySetResult(true);

        public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence errString) =>
            _completion.TrySetCanceled();
    }

    private sealed class CipherPromptCallback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<Cipher> _completion;

        public CipherPromptCallback(TaskCompletionSource<Cipher> completion) => _completion = completion;

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result)
        {
            var cipher = result.CryptoObject?.Cipher;
            if (cipher is null)
                _completion.TrySetException(new InvalidOperationException("La autenticación no devolvió el cipher protegido."));
            else
                _completion.TrySetResult(cipher);
        }

        public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence errString) =>
            _completion.TrySetCanceled();

        public override void OnAuthenticationFailed()
        {
        }
    }
#endif
}
