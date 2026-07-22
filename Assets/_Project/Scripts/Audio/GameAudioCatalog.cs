using UnityEngine;

[CreateAssetMenu(fileName = "GameAudioCatalog", menuName = "Audio/Game Audio Catalog")]
public class GameAudioCatalog : ScriptableObject
{
    [Header("Rewards")]
    public AudioClip questComplete;
    public AudioClip badgeUnlock;

    [Header("Map / AR")]
    public AudioClip pinTap;
    public AudioClip photoShutter;
    public AudioClip photoSaved;

    [Header("UI")]
    public AudioClip tabSwitch;
    public AudioClip popupOpen;
    public AudioClip popupClose;
    public AudioClip buttonPress;

    [Header("Defaults")]
    [Range(0f, 1f)] public float masterVolume = 1f;

    public AudioClip GetClip(SoundId id)
    {
        switch (id)
        {
            case SoundId.QuestComplete: return questComplete;
            case SoundId.BadgeUnlock: return badgeUnlock;
            case SoundId.PinTap: return pinTap;
            case SoundId.PhotoShutter: return photoShutter;
            case SoundId.PhotoSaved: return photoSaved;
            case SoundId.TabSwitch: return tabSwitch;
            case SoundId.PopupOpen: return popupOpen;
            case SoundId.PopupClose: return popupClose;
            case SoundId.ButtonPress: return buttonPress;
            default: return null;
        }
    }
}
