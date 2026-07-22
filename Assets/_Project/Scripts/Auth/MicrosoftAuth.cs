using System;
using System.Threading.Tasks;
using Microsoft.Identity.Client;
using UnityEngine;
using UnityEngine.UI;

public class MicrosoftAuth : MonoBehaviour
{
    private string ClientId = "0520a797-b67e-43e2-8bc1-2383e43f441b";
    private string TenantAuthority = "https://login.microsoftonline.com/organizations";
    private string[] Scopes = { "User.Read" };

    private IPublicClientApplication _app;

    private readonly string[] AllowedDomains = { "newcastle.ac.uk", "ncl.ac.uk" };

    void Start()
    {
        _app = PublicClientApplicationBuilder.Create(ClientId)
            .WithAuthority(TenantAuthority)
            .WithDefaultRedirectUri()
            .Build();
    }

    public async void TriggerLogin()
    {
        try
        {
            Debug.Log("Starting Device Code Authentication Flow...");

            AuthenticationResult result = await _app.AcquireTokenWithDeviceCode(Scopes, deviceCodeResult =>
            {
                string message = $"Go to: {deviceCodeResult.VerificationUrl}\nAnd enter code: {deviceCodeResult.UserCode}";
                Debug.Log(message);
                return Task.FromResult(0);
            }).ExecuteAsync();

            EvaluateUserAccess(result);
        }
        catch (MsalException ex)
        {
            Debug.LogError($"Authentication Failed: {ex.Message}");
        }
    }

    private void EvaluateUserAccess(AuthenticationResult authResult)
    {
        string userEmail = authResult.Account.Username.ToLower();
        bool isAuthorized = false;

        foreach (string domain in AllowedDomains)
        {
            if (userEmail.EndsWith("@" + domain))
            {
                isAuthorized = true;
                break;
            }
        }

        if (isAuthorized)
        {
            Debug.Log($"Access Granted! Welcome, {userEmail}");
        }
        else
        {
            Debug.LogError($"Access Denied! {userEmail} is not a valid Newcastle University account.");
            SignOutUser(authResult.Account);
        }
    }

    private async void SignOutUser(IAccount account)
    {
        await _app.RemoveAsync(account);
        Debug.Log("Unauthorized user removed from local session cache.");
    }
}
