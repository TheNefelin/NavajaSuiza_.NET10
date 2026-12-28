namespace NavajaSuiza.Core.Interfaces;

/// <summary>Autenticación biométrica independiente del cifrado de los datos 2FA.</summary>
public interface IKeystoreKeyCipher
{
    Task<bool> AuthenticateAsync(string promptTitle = "Autenticación biométrica", string cancelText = "Cancelar");

    /// <summary>Solo para recuperar la clave de repositorios cifrados por versiones anteriores.</summary>
    Task<byte[]?> UnwrapAsync(string payload, string promptTitle = "Autenticación biométrica", string cancelText = "Cancelar");
}
