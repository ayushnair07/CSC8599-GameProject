using System;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseAuthManager : MonoBehaviour
{
    public static FirebaseAuthManager Instance { get; private set; }

    [Header("Flow")]
    [SerializeField] private bool autoBootstrapOnStart = true;

    [SerializeField] private bool requireEmailVerification = true;

    private static readonly string[] AllowedDomains =
    {
        "newcastle.ac.uk",
        "ncl.ac.uk"
    };

    private const string PrefDisplayName = "firebase_display_name";

    private FirebaseAuth auth;
    private bool firebaseReady;
    private bool bootstrapStarted;

    public string UserId { get; private set; }
    public string Email { get; private set; }
    public string DisplayName { get; private set; }
    public bool IsLoggedIn => auth != null && auth.CurrentUser != null;
    public bool HasPersistedSession => IsLoggedIn;

    public event Action OnAuthSucceeded;
    public event Action<string> OnAuthFailed;
    public event Action<string> OnPasswordResetResult;
    public event Action OnSignedOut;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DisplayName = PlayerPrefs.GetString(PrefDisplayName, string.Empty);
    }

    private void Start()
    {
        if (autoBootstrapOnStart)
            BootstrapAuth();
    }

    public void BootstrapAuth()
    {
        if (bootstrapStarted)
            return;

        bootstrapStarted = true;
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted || task.IsCanceled)
            {
                OnAuthFailed?.Invoke("Could not initialise Firebase.");
                Debug.LogError($"[FirebaseAuth] Dependency check failed: {task.Exception}");
                return;
            }

            DependencyStatus status = task.Result;
            if (status != DependencyStatus.Available)
            {
                OnAuthFailed?.Invoke($"Firebase dependencies unavailable: {status}");
                Debug.LogError($"[FirebaseAuth] Dependencies not available: {status}");
                return;
            }

            try
            {
                FirebaseApp app = FirebaseApp.DefaultInstance;
                if (app == null)
                {
                    OnAuthFailed?.Invoke("Firebase config missing. Check StreamingAssets/google-services-desktop.json.");
                    return;
                }

                auth = FirebaseAuth.DefaultInstance;
                firebaseReady = true;
                auth.StateChanged += HandleAuthStateChanged;

                if (PlayerProfileService.Instance != null)
                    PlayerProfileService.Instance.InitialiseDatabase();

                if (auth.CurrentUser != null)
                {
                    ApplyUser(auth.CurrentUser);
                    CompleteAuthWithProfile();
                }
                else
                {
                    OnAuthFailed?.Invoke("No saved session.");
                }
            }
            catch (Exception ex)
            {
                firebaseReady = false;
                OnAuthFailed?.Invoke("Firebase config missing. Add google-services-desktop.json to StreamingAssets.");
                Debug.LogError($"[FirebaseAuth] Failed to create FirebaseApp: {ex.Message}");
            }
        });
    }

    public void Register(string email, string password, string displayName = null)
    {
        if (!EnsureReady())
            return;

        email = (email ?? string.Empty).Trim();

        if (!IsNewcastleStudentEmail(email))
        {
            OnAuthFailed?.Invoke("Only Newcastle University student emails (@newcastle.ac.uk or @ncl.ac.uk) can create an account.");
            return;
        }

        if (!ValidatePassword(password, out string passwordError))
        {
            OnAuthFailed?.Invoke(passwordError);
            return;
        }

        auth.CreateUserWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled)
                {
                    OnAuthFailed?.Invoke("Registration was cancelled.");
                    return;
                }

                if (task.IsFaulted)
                {
                    OnAuthFailed?.Invoke(GetFriendlyError(task.Exception));
                    return;
                }

                FirebaseUser user = task.Result.User;
                ApplyUser(user, displayName);

                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    UserProfile profile = new UserProfile { DisplayName = displayName.Trim() };
                    user.UpdateUserProfileAsync(profile).ContinueWithOnMainThread(_ =>
                    {
                        ApplyUser(user, displayName);
                        FinishRegistration(user);
                    });
                    return;
                }

                FinishRegistration(user);
            });
    }

    private void FinishRegistration(FirebaseUser user)
    {
        if (!requireEmailVerification)
        {
            CompleteAuthWithProfile();
            return;
        }

        user.SendEmailVerificationAsync().ContinueWithOnMainThread(task =>
        {
            if (auth != null)
                auth.SignOut();
            ClearLocalUser();

            if (task.IsFaulted || task.IsCanceled)
            {
                Debug.LogError($"[FirebaseAuth] Could not send verification email: {task.Exception}");
                OnAuthFailed?.Invoke("Account created, but we couldn't send the verification email. Try signing in to resend it.");
                return;
            }

            OnAuthFailed?.Invoke("Account created! Check your inbox, verify your email, then sign in.");
        });
    }

    public void Login(string email, string password)
    {
        if (!EnsureReady())
            return;

        email = (email ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
        {
            OnAuthFailed?.Invoke("Please enter a valid email address.");
            return;
        }

        if (!ValidatePassword(password, out string passwordError))
        {
            OnAuthFailed?.Invoke(passwordError);
            return;
        }

        auth.SignInWithEmailAndPasswordAsync(email, password)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled)
                {
                    OnAuthFailed?.Invoke("Sign in was cancelled.");
                    return;
                }

                if (task.IsFaulted)
                {
                    OnAuthFailed?.Invoke(GetFriendlyError(task.Exception));
                    return;
                }

                FirebaseUser user = task.Result.User;

                if (!requireEmailVerification)
                {
                    ApplyUser(user);
                    CompleteAuthWithProfile();
                    return;
                }

                // Refresh so a just-clicked verification link is picked up.
                user.ReloadAsync().ContinueWithOnMainThread(_ =>
                {
                    if (user.IsEmailVerified)
                    {
                        ApplyUser(user);
                        CompleteAuthWithProfile();
                        return;
                    }

                    user.SendEmailVerificationAsync();
                    if (auth != null)
                        auth.SignOut();
                    ClearLocalUser();
                    OnAuthFailed?.Invoke("Please verify your email first. We've sent a fresh link to your inbox.");
                });
            });
    }

    public void SendPasswordReset(string email)
    {
        if (!EnsureReady())
            return;

        email = (email ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
        {
            OnPasswordResetResult?.Invoke("Enter a valid email address first.");
            return;
        }

        auth.SendPasswordResetEmailAsync(email).ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
                Debug.LogWarning($"[FirebaseAuth] Password reset request: {task.Exception}");

            OnPasswordResetResult?.Invoke(
                "If an account exists for this email, a password reset link will be sent.");
        });
    }

    public void SignOut()
    {
        if (auth != null)
            auth.SignOut();

        if (PlayerProfileService.Instance != null)
            PlayerProfileService.Instance.ClearProfile();

        if (QuestProgressService.Instance != null)
            QuestProgressService.Instance.Clear();

        if (BadgeService.Instance != null)
            BadgeService.Instance.Clear();

        ClearLocalUser();
        OnSignedOut?.Invoke();
        Debug.Log("[FirebaseAuth] Signed out. Ready for another login.");
    }

    private void CompleteAuthWithProfile()
    {
        PlayerProfileService profiles = PlayerProfileService.Instance;
        if (profiles == null)
        {
            Debug.LogWarning("[FirebaseAuth] PlayerProfileService missing; continuing without cloud profile.");
            OnAuthSucceeded?.Invoke();
            return;
        }

        void OnReady(PlayerProfile _)
        {
            profiles.OnProfileReady -= OnReady;
            profiles.OnProfileFailed -= OnFailed;
            Debug.Log($"[FirebaseAuth] Auth + profile ready: {Email}");
            OnAuthSucceeded?.Invoke();
        }

        void OnFailed(string message)
        {
            profiles.OnProfileReady -= OnReady;
            profiles.OnProfileFailed -= OnFailed;
            OnAuthFailed?.Invoke($"Signed in, but profile failed: {message}");
        }

        profiles.OnProfileReady += OnReady;
        profiles.OnProfileFailed += OnFailed;
        profiles.EnsureProfile(UserId, Email, DisplayName);
    }

    public static bool IsNewcastleStudentEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        string normalised = email.Trim().ToLowerInvariant();
        foreach (string domain in AllowedDomains)
        {
            if (normalised.EndsWith("@" + domain, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private void HandleAuthStateChanged(object sender, EventArgs e)
    {
        if (auth == null)
            return;

        if (auth.CurrentUser != null)
            ApplyUser(auth.CurrentUser);
        else
            ClearLocalUser();
    }

    private bool EnsureReady()
    {
        if (firebaseReady && auth != null)
            return true;

        if (bootstrapStarted)
            OnAuthFailed?.Invoke("Firebase is still starting or failed to load. Check the Console for config errors.");
        else
        {
            OnAuthFailed?.Invoke("Firebase is still starting. Please try again in a moment.");
            BootstrapAuth();
        }

        return false;
    }

    private void ApplyUser(FirebaseUser user, string displayNameOverride = null)
    {
        if (user == null)
        {
            ClearLocalUser();
            return;
        }

        UserId = user.UserId;
        Email = user.Email;

        if (!string.IsNullOrWhiteSpace(displayNameOverride))
            DisplayName = displayNameOverride.Trim();
        else if (!string.IsNullOrEmpty(user.DisplayName))
            DisplayName = user.DisplayName;
        else if (string.IsNullOrEmpty(DisplayName))
            DisplayName = string.IsNullOrEmpty(Email) ? "Explorer" : Email.Split('@')[0];

        PlayerPrefs.SetString(PrefDisplayName, DisplayName ?? string.Empty);
        PlayerPrefs.Save();
    }

    private void ClearLocalUser()
    {
        UserId = null;
        Email = null;
        DisplayName = null;
        PlayerPrefs.DeleteKey(PrefDisplayName);
        PlayerPrefs.Save();
    }

    private static bool ValidatePassword(string password, out string error)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            error = "Password must be at least 6 characters.";
            return false;
        }

        error = null;
        return true;
    }

    private static string GetFriendlyError(AggregateException exception)
    {
        if (exception == null)
            return "Authentication failed.";

        foreach (Exception inner in exception.Flatten().InnerExceptions)
        {
            if (inner is FirebaseException firebaseException)
            {
                AuthError errorCode = (AuthError)firebaseException.ErrorCode;
                switch (errorCode)
                {
                    case AuthError.EmailAlreadyInUse:
                        return "An account with this email already exists. Please sign in.";
                    case AuthError.WrongPassword:
                    case AuthError.InvalidEmail:
                    case AuthError.UserNotFound:
                        return "Incorrect email or password.";
                    case AuthError.WeakPassword:
                        return "Password must be at least 6 characters.";
                    case AuthError.TooManyRequests:
                        return "Too many attempts. Try again later.";
                    case AuthError.UserDisabled:
                        return "This account has been disabled.";
                    case AuthError.NetworkRequestFailed:
                        return "Network error. Check your connection and try again.";
                    default:
                        return firebaseException.Message;
                }
            }
        }

        return exception.GetBaseException().Message;
    }

    private void OnDestroy()
    {
        if (auth != null)
            auth.StateChanged -= HandleAuthStateChanged;

        if (Instance == this)
            Instance = null;
    }
}
