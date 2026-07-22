using System;
using System.Collections.Generic;
using System.Text;
using Firebase;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;

public class PlayerProfileService : MonoBehaviour
{
    public static PlayerProfileService Instance { get; private set; }

    [Header("Realtime Database")]
    [SerializeField] private string databaseUrl = "https://newcastle-ar-app-default-rtdb.firebaseio.com";
    [SerializeField] private bool allowLocalProfileFallback = true;

    public PlayerProfile CurrentProfile { get; private set; }
    public bool IsProfileReady => CurrentProfile != null && !string.IsNullOrEmpty(CurrentProfile.userId);
    public bool IsUsingLocalFallback { get; private set; }

    public event Action<PlayerProfile> OnProfileReady;
    public event Action<string> OnProfileFailed;

    private FirebaseDatabase database;
    private DatabaseReference usersRoot;

    // Used to ignore a Firebase callback if the player changes account midway.
    int profileRequestId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void InitialiseDatabase()
    {
        try
        {
            FirebaseApp app = FirebaseApp.DefaultInstance;
            if (app == null)
            {
                Debug.LogError("[PlayerProfile] FirebaseApp.DefaultInstance is null.");
                usersRoot = null;
                return;
            }

            string url = NormalizeDatabaseUrl(databaseUrl);
            if (string.IsNullOrEmpty(url))
            {
                Debug.LogError("[PlayerProfile] Database URL is empty. Set it on Player Profile Service.");
                usersRoot = null;
                return;
            }

            app.Options.DatabaseUrl = new Uri(url);

            database = FirebaseDatabase.GetInstance(app, url);
#if UNITY_EDITOR
            database.SetPersistenceEnabled(false);
#endif
            usersRoot = database.RootReference.Child("users");
            Debug.Log($"[PlayerProfile] Realtime Database ready: {url}");
        }
        catch (Exception ex)
        {
            usersRoot = null;
            database = null;
            Debug.LogError($"[PlayerProfile] Failed to initialise database: {ex}");
        }
    }

    public void EnsureProfile(string userId, string email, string displayName)
    {
        if (string.IsNullOrEmpty(userId))
        {
            OnProfileFailed?.Invoke("Missing user id for profile.");
            return;
        }

        int requestId = ++profileRequestId;

        if (usersRoot == null)
            InitialiseDatabase();

        if (usersRoot == null)
        {
            HandleDatabaseUnavailable(requestId, userId, email, displayName,
                "Database is not ready. Create Realtime Database in Firebase Console and paste the exact URL.");
            return;
        }

        DatabaseReference userRef = usersRoot.Child(userId);
        userRef.GetValueAsync().ContinueWithOnMainThread(task =>
        {
            if (!IsCurrentRequest(requestId, userId))
            {
                Debug.Log("[PlayerProfile] Ignoring stale profile load (account changed).");
                return;
            }

            if (task.IsCanceled)
            {
                HandleDatabaseUnavailable(requestId, userId, email, displayName, "Profile load was cancelled.");
                return;
            }

            if (task.IsFaulted)
            {
                string detail = FormatFirebaseException(task.Exception);
                Debug.LogError(
                    "[PlayerProfile] Load failed.\n" +
                    detail + "\n" +
                    "Checklist:\n" +
                    "1) Firebase Console > Realtime Database > Create database (if missing)\n" +
                    "2) Copy the URL from the Data tab into Player Profile Service > Database Url\n" +
                    "   (regional URLs look like https://PROJECT-default-rtdb.REGION.firebasedatabase.app)\n" +
                    "3) Rules must allow auth users to read/write their own users/{uid}\n" +
                    "4) USE_AUTH_EMULATOR log is normal and can be ignored");

                HandleDatabaseUnavailable(requestId, userId, email, displayName, detail);
                return;
            }

            IsUsingLocalFallback = false;
            DataSnapshot snapshot = task.Result;
            if (snapshot != null && snapshot.Exists)
            {
                var data = snapshot.Value as IDictionary<string, object>;
                CurrentProfile = PlayerProfile.FromSnapshot(userId, data);
                if (string.IsNullOrEmpty(CurrentProfile.email))
                    CurrentProfile.email = email ?? string.Empty;
                if (string.IsNullOrEmpty(CurrentProfile.displayName))
                    CurrentProfile.displayName = displayName ?? string.Empty;

                CurrentProfile.lastLoginAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                userRef.Child("lastLoginAt").SetValueAsync(CurrentProfile.lastLoginAt);

                OnProfileReady?.Invoke(CurrentProfile);
                Debug.Log($"[PlayerProfile] Loaded existing profile for {CurrentProfile.email} (quests={CurrentProfile.questsCompleted})");
                return;
            }

            PlayerProfile created = PlayerProfile.CreateNew(userId, email, displayName);
            userRef.SetValueAsync(created.ToDictionary()).ContinueWithOnMainThread(writeTask =>
            {
                if (!IsCurrentRequest(requestId, userId))
                {
                    Debug.Log("[PlayerProfile] Ignoring stale profile create (account changed).");
                    return;
                }

                if (writeTask.IsFaulted || writeTask.IsCanceled)
                {
                    string detail = FormatFirebaseException(writeTask.Exception);
                    Debug.LogError($"[PlayerProfile] Create failed.\n{detail}");
                    HandleDatabaseUnavailable(requestId, userId, email, displayName, detail);
                    return;
                }

                IsUsingLocalFallback = false;
                CurrentProfile = created;
                OnProfileReady?.Invoke(CurrentProfile);
                Debug.Log($"[PlayerProfile] Created profile for {created.email}");
            });
        });
    }

    void HandleDatabaseUnavailable(int requestId, string userId, string email, string displayName, string reason)
    {
        if (!IsCurrentRequest(requestId, userId))
            return;

        if (!allowLocalProfileFallback)
        {
            OnProfileFailed?.Invoke(reason);
            return;
        }

        IsUsingLocalFallback = true;
        CurrentProfile = PlayerProfile.CreateNew(userId, email, displayName);
        OnProfileReady?.Invoke(CurrentProfile);
        Debug.LogWarning(
            "[PlayerProfile] Using LOCAL profile fallback (Firebase Database unavailable).\n" +
            "Progress will NOT sync to cloud until the database URL/rules are fixed.\n" +
            "Reason: " + reason);
    }

    bool IsCurrentRequest(int requestId, string userId)
    {
        if (requestId != profileRequestId)
            return false;

        if (FirebaseAuthManager.Instance != null
            && !string.IsNullOrEmpty(FirebaseAuthManager.Instance.UserId)
            && FirebaseAuthManager.Instance.UserId != userId)
            return false;

        return true;
    }

    public DatabaseReference GetUserReference(string userId)
    {
        if (IsUsingLocalFallback)
            return null;

        if (usersRoot == null)
            InitialiseDatabase();

        if (usersRoot == null || string.IsNullOrEmpty(userId))
            return null;

        return usersRoot.Child(userId);
    }

    public void ClearProfile()
    {
        profileRequestId++;
        CurrentProfile = null;
        IsUsingLocalFallback = false;
    }

    static string NormalizeDatabaseUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return string.Empty;

        url = url.Trim();
        while (url.EndsWith("/"))
            url = url.Substring(0, url.Length - 1);
        return url;
    }

    static string FormatFirebaseException(Exception exception)
    {
        if (exception == null)
            return "Unknown database error (Internal task faulted).";

        var sb = new StringBuilder();
        if (exception is AggregateException aggregate)
        {
            foreach (Exception inner in aggregate.Flatten().InnerExceptions)
                sb.AppendLine(inner.ToString());
        }
        else
        {
            sb.AppendLine(exception.ToString());
        }

        string text = sb.ToString().Trim();
        return string.IsNullOrEmpty(text) ? exception.Message : text;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
