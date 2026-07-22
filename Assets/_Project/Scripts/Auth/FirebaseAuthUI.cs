using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FirebaseAuthUI : MonoBehaviour
{
    [Header("Panels")]
    public GameObject authRoot;
    public GameObject loginPopup;
    public GameObject signupPopup;

    [Header("Game Flow")]
    public UI_Manager uiManager;

    [Header("Sign In")]
    public TMP_InputField loginEmailField;
    public TMP_InputField loginPasswordField;
    public Button loginButton;
    public Button forgotPasswordButton;
    public Button showSignupButton;
    public TMP_Text loginStatusText;

    [Header("Sign Up")]
    public TMP_InputField signupEmailField;
    public TMP_InputField signupUsernameField;
    public TMP_InputField signupPasswordField;
    public Button signupButton;
    public Button showLoginButton;
    public TMP_Text signupStatusText;

    private bool isBusy;

    private void Awake()
    {
        ConfigureFields();
        WireButtons();

        if (uiManager != null)
            uiManager.ShowLockedForAuth();
    }

    private void OnEnable()
    {
        if (FirebaseAuthManager.Instance != null)
            Subscribe(FirebaseAuthManager.Instance);
    }

    private void Start()
    {
        HideAuthUi();

        FirebaseAuthManager auth = FirebaseAuthManager.Instance;
        if (auth == null)
        {
            Debug.LogError("[FirebaseAuthUI] FirebaseAuthManager missing from the scene.");
            ShowLogin();
            SetStatus("Auth system not ready.");
            return;
        }

        Subscribe(auth);

        if (!auth.IsLoggedIn)
            ShowLogin();
    }

    private void OnDisable()
    {
        if (FirebaseAuthManager.Instance != null)
            Unsubscribe(FirebaseAuthManager.Instance);
    }

    private void Subscribe(FirebaseAuthManager auth)
    {
        auth.OnAuthSucceeded -= HandleAuthSucceeded;
        auth.OnAuthFailed -= HandleAuthFailed;
        auth.OnPasswordResetResult -= HandlePasswordResetResult;
        auth.OnSignedOut -= HandleSignedOut;
        auth.OnAuthSucceeded += HandleAuthSucceeded;
        auth.OnAuthFailed += HandleAuthFailed;
        auth.OnPasswordResetResult += HandlePasswordResetResult;
        auth.OnSignedOut += HandleSignedOut;
    }

    private void Unsubscribe(FirebaseAuthManager auth)
    {
        auth.OnAuthSucceeded -= HandleAuthSucceeded;
        auth.OnAuthFailed -= HandleAuthFailed;
        auth.OnPasswordResetResult -= HandlePasswordResetResult;
        auth.OnSignedOut -= HandleSignedOut;
    }

    private void ConfigureFields()
    {
        if (loginPasswordField != null)
            loginPasswordField.contentType = TMP_InputField.ContentType.Password;

        if (signupPasswordField != null)
            signupPasswordField.contentType = TMP_InputField.ContentType.Password;

        ConfigureEditableField(loginEmailField);
        ConfigureEditableField(signupEmailField);
        ConfigureEditableField(signupUsernameField);
    }

    private static void ConfigureEditableField(TMP_InputField field)
    {
        if (field != null)
            field.onFocusSelectAll = false;
    }

    private void WireButtons()
    {
        Wire(loginButton, OnLoginClicked);
        Wire(signupButton, OnSignupClicked);
        Wire(forgotPasswordButton, OnForgotPasswordClicked);
        Wire(showSignupButton, ShowSignup);
        Wire(showLoginButton, ShowLogin);
    }

    private static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    private void OnLoginClicked()
    {
        if (isBusy || FirebaseAuthManager.Instance == null)
            return;

        string email = loginEmailField != null ? loginEmailField.text : string.Empty;
        string password = loginPasswordField != null ? loginPasswordField.text : string.Empty;

        isBusy = true;
        SetStatus("Signing in...");
        SoundManager.Play(SoundId.ButtonPress);
        FirebaseAuthManager.Instance.Login(email, password);
    }

    private void OnSignupClicked()
    {
        if (isBusy || FirebaseAuthManager.Instance == null)
            return;

        string email = signupEmailField != null ? signupEmailField.text : string.Empty;
        string password = signupPasswordField != null ? signupPasswordField.text : string.Empty;
        string username = signupUsernameField != null ? signupUsernameField.text : string.Empty;

        if (!FirebaseAuthManager.IsNewcastleStudentEmail(email))
        {
            SetStatus("Only Newcastle University student emails can create an account.");
            return;
        }

        isBusy = true;
        SetStatus("Creating account...");
        SoundManager.Play(SoundId.ButtonPress);
        FirebaseAuthManager.Instance.Register(email, password, username);
    }

    private void OnForgotPasswordClicked()
    {
        if (isBusy || FirebaseAuthManager.Instance == null)
            return;

        string email = loginEmailField != null
            ? (loginEmailField.text ?? string.Empty).Trim()
            : string.Empty;

        if (string.IsNullOrWhiteSpace(email))
        {
            SetStatus("Enter your email address first.");
            loginEmailField?.ActivateInputField();
            return;
        }

        if (!email.Contains("@"))
        {
            SetStatus("Enter a valid email address first.");
            loginEmailField?.ActivateInputField();
            return;
        }

        isBusy = true;
        SetStatus("Requesting password reset...");
        SoundManager.Play(SoundId.ButtonPress);
        FirebaseAuthManager.Instance.SendPasswordReset(email);
    }

    private void HandleAuthSucceeded()
    {
        isBusy = false;
        HideAuthUi();
        SetStatus(string.Empty);

        PlayerProfile profile = PlayerProfileService.Instance != null
            ? PlayerProfileService.Instance.CurrentProfile
            : null;

        if (profile != null)
            Debug.Log($"[FirebaseAuthUI] Welcome {profile.displayName} | quests={profile.questsCompleted}");

        if (uiManager != null)
            uiManager.ShowHomeAfterAuth();
        else
            Debug.LogWarning("[FirebaseAuthUI] UI_Manager not assigned; auth succeeded but UI was not unlocked.");
    }

    private void HandleSignedOut()
    {
        isBusy = false;
        ClearAuthFields();

        if (uiManager != null)
            uiManager.ShowLoggedOutState();

        ShowLogin();
        SetStatus("Signed out. Sign in with the same or another Newcastle account.");
        Debug.Log("[FirebaseAuthUI] Returned to login after sign out.");
    }

    private void HandleAuthFailed(string message)
    {
        isBusy = false;

        // Silent restore failed — show login.
        if (authRoot == null || !authRoot.activeSelf
            || (loginPopup != null && !loginPopup.activeSelf
                && signupPopup != null && !signupPopup.activeSelf))
        {
            ShowLogin();
            if (!string.IsNullOrEmpty(message) && message != "No saved session.")
                SetStatus(message);
            else
                SetStatus(string.Empty);
            return;
        }

        SetStatus(message);
    }

    private void HandlePasswordResetResult(string message)
    {
        isBusy = false;
        SetStatus(message);
    }

    public void ShowLogin()
    {
        if (uiManager != null && uiManager.GameCanvas != null)
            uiManager.GameCanvas.SetActive(true);

        bool switchingFromSignup = signupPopup != null && signupPopup.activeSelf;

        if (authRoot != null)
            authRoot.SetActive(true);

        if (loginPopup != null)
            loginPopup.SetActive(true);

        if (signupPopup != null)
            signupPopup.SetActive(false);

        if (switchingFromSignup)
            ClearAuthFields();

        SetStatus(string.Empty);
    }

    public void ShowSignup()
    {
        bool switchingFromLogin = loginPopup != null && loginPopup.activeSelf;

        if (authRoot != null)
            authRoot.SetActive(true);

        if (loginPopup != null)
            loginPopup.SetActive(false);

        if (signupPopup != null)
            signupPopup.SetActive(true);

        if (switchingFromLogin)
            ClearAuthFields();

        SetStatus(string.Empty);
    }

    private void HideAuthUi()
    {
        if (authRoot != null)
            authRoot.SetActive(false);

        if (loginPopup != null)
            loginPopup.SetActive(false);

        if (signupPopup != null)
            signupPopup.SetActive(false);
    }

    private void ClearAuthFields()
    {
        if (loginEmailField != null) loginEmailField.text = string.Empty;
        if (loginPasswordField != null) loginPasswordField.text = string.Empty;
        if (signupEmailField != null) signupEmailField.text = string.Empty;
        if (signupUsernameField != null) signupUsernameField.text = string.Empty;
        if (signupPasswordField != null) signupPasswordField.text = string.Empty;
    }

    private void SetStatus(string message)
    {
        if (loginStatusText != null)
            loginStatusText.text = message ?? string.Empty;

        if (signupStatusText != null)
            signupStatusText.text = message ?? string.Empty;
    }
}
