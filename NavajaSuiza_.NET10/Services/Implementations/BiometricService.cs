using Microsoft.Maui.ApplicationModel;
using NavajaSuiza.Core.Interfaces;
#if ANDROID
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

    public Task<bool> AuthenticateAsync(string title, string cancelText)
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        if (activity is not AndroidX.Fragment.App.FragmentActivity fragmentActivity)
            return Task.FromResult(false);

        var completion = new TaskCompletionSource<bool>();
        var executor = ContextCompat.GetMainExecutor(activity);
        var prompt = new BiometricPrompt(fragmentActivity, executor, new PromptCallback(completion));

        var info = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle(title)
            .SetNegativeButtonText(cancelText)
            .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricWeak)
            .Build();

        prompt.Authenticate(info);
        return completion.Task;
#else
        return Task.FromResult(false);
#endif
    }

#if ANDROID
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
