using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const string VolumePreference = "westline.options.volume";
        private const string SensitivityPreference = "westline.options.sensitivity";
        private const string FieldOfViewPreference = "westline.options.fieldOfView";
        private const string OpeningGuidePreference = "westline.options.openingGuide";
        private const string ToggleSprintPreference = "westline.options.toggleSprint";
        // Older previews wrote the old tap default even when only sprint was changed.
        private const string RepeatJumpPreference = "westline.options.holdToChain";
        private const string HudSizePreference = "westline.options.hudSize";
        private const string ShadowsPreference = "westline.options.shadows";
        private const string FrameLimitPreference = "westline.options.frameLimit";
        private const string ViewDistancePreference = "westline.options.viewDistance";
        internal const float MinimumSensitivity = 0.6f;
        internal const float MaximumSensitivity = 4.0f;
        internal const float MinimumFieldOfView = 55f;
        internal const float MaximumFieldOfView = 88f;

        private float defaultSensitivity;
        private float defaultFieldOfView;
        private float defaultViewDistance;
        private float defaultFogStart;
        private float defaultFogEnd;
        private int viewDistanceOverride;
        private int defaultVSync;
        private LightShadows defaultShadows;
        private bool optionsChanged;

        internal float GameVolume => AudioListener.volume;
        internal float LookSensitivity => player.LookSensitivity;
        internal float FieldOfView => player.View.fieldOfView;
        internal bool ShowOpeningGuide { get; private set; }
        internal bool ToggleSprint => player.ToggleSprint;
        internal bool RepeatJump => player.RepeatJump;
        internal int HudSizePercent { get; private set; } = 100;
        internal float HudScale => HudSizePercent / 100f;
        internal bool ShadowsEnabled { get; private set; }
        internal int FrameLimit { get; private set; }
        internal int ViewDistance => Mathf.RoundToInt(player.View.farClipPlane);

        private void LoadOptions()
        {
            defaultSensitivity = player.LookSensitivity;
            defaultFieldOfView = player.View.fieldOfView;
            defaultViewDistance = player.View.farClipPlane;
            defaultFogStart = RenderSettings.fogStartDistance;
            defaultFogEnd = RenderSettings.fogEndDistance;
            defaultVSync = QualitySettings.vSyncCount;
            defaultShadows = mallKeyLight.shadows;
            ShowOpeningGuide = PlayerPrefs.GetInt(OpeningGuidePreference, 1) != 0;
            int savedHudSize = PlayerPrefs.GetInt(HudSizePreference, 100);
            HudSizePercent = savedHudSize is 115 or 130 ? savedHudSize : 100;
            ApplyMovementOptions(PlayerPrefs.GetInt(ToggleSprintPreference, 0) != 0,
                PlayerPrefs.GetInt(RepeatJumpPreference, 1) != 0);
            ApplyOptionValues(PlayerPrefs.GetFloat(VolumePreference, 1f),
                PlayerPrefs.GetFloat(SensitivityPreference, defaultSensitivity),
                PlayerPrefs.GetFloat(FieldOfViewPreference, defaultFieldOfView));
            ApplyGraphicsOptions(PlayerPrefs.GetInt(ShadowsPreference, 1) != 0, PlayerPrefs.GetInt(FrameLimitPreference, 0));
            ApplyViewDistance(PlayerPrefs.GetInt(ViewDistancePreference, 0));
        }

        internal void ApplyOptions(float volume, float sensitivity, float fieldOfView)
        {
            ApplyOptionValues(volume, sensitivity, fieldOfView);
            PlayerPrefs.SetFloat(VolumePreference, GameVolume);
            PlayerPrefs.SetFloat(SensitivityPreference, LookSensitivity);
            PlayerPrefs.SetFloat(FieldOfViewPreference, FieldOfView);
            optionsChanged = true;
        }

        private void ApplyOptionValues(float volume, float sensitivity, float fieldOfView)
        {
            AudioListener.volume = Mathf.Clamp01(float.IsFinite(volume) ? volume : 1f);
            player.LookSensitivity = Mathf.Clamp(float.IsFinite(sensitivity) ? sensitivity : defaultSensitivity,
                MinimumSensitivity, MaximumSensitivity);
            player.View.fieldOfView = Mathf.Clamp(float.IsFinite(fieldOfView) ? fieldOfView : defaultFieldOfView,
                MinimumFieldOfView, MaximumFieldOfView);
        }

        internal void SetOpeningGuide(bool show)
        {
            ShowOpeningGuide = show;
            PlayerPrefs.SetInt(OpeningGuidePreference, show ? 1 : 0);
            optionsChanged = true;
        }

        internal void SetMovementOptions(bool toggleSprint, bool repeatJump)
        {
            ApplyMovementOptions(toggleSprint, repeatJump);
            PlayerPrefs.SetInt(ToggleSprintPreference, toggleSprint ? 1 : 0);
            PlayerPrefs.SetInt(RepeatJumpPreference, repeatJump ? 1 : 0);
            optionsChanged = true;
        }

        internal void SetHudSize(int percent)
        {
            HudSizePercent = percent;
            PlayerPrefs.SetInt(HudSizePreference, percent);
            optionsChanged = true;
        }

        internal void SetViewDistance(int distance)
        {
            ApplyViewDistance(distance);
            PlayerPrefs.SetInt(ViewDistancePreference, viewDistanceOverride);
            optionsChanged = true;
        }

        private void ApplyViewDistance(int distance)
        {
            viewDistanceOverride = distance is 50 or 70 ? distance : 0;
            float clip = viewDistanceOverride == 0 ? defaultViewDistance : Mathf.Min(defaultViewDistance, viewDistanceOverride);
            player.View.farClipPlane = clip;
            float fogScale = clip / defaultViewDistance;
            RenderSettings.fogStartDistance = defaultFogStart * fogScale;
            RenderSettings.fogEndDistance = defaultFogEnd * fogScale;
        }

        internal void SetGraphicsOptions(bool shadows, int frameLimit)
        {
            ApplyGraphicsOptions(shadows, frameLimit);
            PlayerPrefs.SetInt(ShadowsPreference, ShadowsEnabled ? 1 : 0);
            PlayerPrefs.SetInt(FrameLimitPreference, FrameLimit);
            optionsChanged = true;
        }

        private void ApplyGraphicsOptions(bool shadows, int frameLimit)
        {
            ShadowsEnabled = shadows;
            mallKeyLight.shadows = shadows ? defaultShadows : LightShadows.None;
            FrameLimit = frameLimit is 30 or 60 or 120 ? frameLimit : 0;
            QualitySettings.vSyncCount = FrameLimit == 0 ? defaultVSync : 0;
            Application.targetFrameRate = FrameLimit == 0 ? MallBootstrap.DefaultFrameTarget : FrameLimit;
        }

        private void ApplyMovementOptions(bool toggleSprint, bool repeatJump)
        {
            player.ConfigureMovementOptions(toggleSprint, repeatJump);
        }

        internal void ResetOptions()
        {
            ApplyOptions(1f, defaultSensitivity, defaultFieldOfView);
            SetOpeningGuide(true);
            SetMovementOptions(false, true);
            SetHudSize(100);
            SetGraphicsOptions(true, 0);
            SetViewDistance(0);
        }

        internal void SaveOptions()
        {
            if (!optionsChanged)
                return;

            PlayerPrefs.Save();
            optionsChanged = false;
        }
    }
}
