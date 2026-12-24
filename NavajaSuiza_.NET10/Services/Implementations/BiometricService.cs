using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
using Android.OS;
using AndroidX.Biometric;
using AndroidX.Core.Content;
#endif

namespace NavajaSuiza_.NET10.Services.Implementations;

public class BiometricService : IBiometricService
{
    public Task<bool> IsAvailableAsync()
    {
#if ANDROID
        var manager = BiometricManager.From(Platform.AppContext);
        var status = manager.CanAuthenticate(BiometricManager.Authenticators.BiometricWeak);
        return Task.FromResult(status == BiometricManager.BiometricSuccess);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<bool> IsVaultAvailableAsync()
    {
#if ANDROID
        var manager = BiometricManager.From(Platform.AppContext);
        var authenticators = Build.VERSION.SdkInt >= BuildVersionCodes.R
            ? BiometricManager.Authenticators.BiometricStrong | BiometricManager.Authenticators.DeviceCredential
            : BiometricManager.Authenticators.BiometricStrong;
        return Task.FromResult(manager.CanAuthenticate(authenticators) == BiometricManager.BiometricSuccess);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<bool> AuthenticateAsync(string title, string cancelText)
    {
#if ANDROID
        return AuthenticateAsync(title, cancelText, BiometricManager.Authenticators.BiometricWeak, true);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<bool> AuthenticateForVaultAsync(string title, string cancelText)
    {
#if ANDROID
        var strong = Build.VERSION.SdkInt >= BuildVersionCodes.R
            ? BiometricManager.Authenticators.BiometricStrong | BiometricManager.Authenticators.DeviceCredential
            : BiometricManager.Authenticators.BiometricStrong;
        return AuthenticateAsync(title, cancelText, strong, Build.VERSION.SdkInt < BuildVersionCodes.R);
#else
        return Task.FromResult(false);
#endif
    }

#if ANDROID
    private Task<bool> AuthenticateAsync(string title, string cancelText, int authenticators, bool showCancelButton)
    {
        var activity = Platform.CurrentActivity;
        if (activity is not AndroidX.Fragment.App.FragmentActivity fragmentActivity)
            return Task.FromResult(false);

        var completion = new TaskCompletionSource<bool>();
        var executor = ContextCompat.GetMainExecutor(activity);
        var prompt = new BiometricPrompt(fragmentActivity, executor, new PromptCallback(completion));

        var builder = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle(title)
            .SetAllowedAuthenticators(authenticators);

        // Con DEVICE_CREDENTIAL permitido (API 30+), Android prohíbe SetNegativeButtonText.
        if (showCancelButton)
            builder.SetNegativeButtonText(cancelText);

        prompt.Authenticate(builder.Build());
        return completion.Task;
    }

    private sealed class PromptCallback : BiometricPrompt.AuthenticationCallback
    {
        private readonly TaskCompletionSource<bool> _completion;

        public PromptCallback(TaskCompletionSource<bool> completion) => _completion = completion;

        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result) =>
            _completion.TrySetResult(true);

        public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence errString) =>
            _completion.TrySetResult(false);

        public override void OnAuthenticationFailed()
        {
            // Fallo puntual: el diálogo sigue abierto y el usuario puede reintentar.
        }
    }
#endif
}
