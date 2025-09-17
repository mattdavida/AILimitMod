using UnityEngine;

namespace AILimitMod.Core
{
    /// <summary>
    /// Handles toast notification display and management for AI Limit mod.
    /// Based on proven Silksong mod patterns (20K downloads).
    /// </summary>
    public class ToastSystem
    {
        private string lastToastMessage = "";
        private float toastTimer = 0f;
        private const float TOAST_DURATION = 3f;

        /// <summary>
        /// Shows a toast notification for the default duration (3 seconds).
        /// </summary>
        /// <param name="message">The message to display</param>
        public void ShowToast(string message)
        {
            lastToastMessage = message;
            toastTimer = TOAST_DURATION;
        }

        /// <summary>
        /// Updates the toast timer. Call this every frame from your main Update loop.
        /// </summary>
        /// <param name="deltaTime">Time since last frame (typically Time.deltaTime)</param>
        public void Update(float deltaTime)
        {
            if (toastTimer > 0f)
            {
                toastTimer -= deltaTime;
            }
        }

        /// <summary>
        /// Renders the toast notification if one is active.
        /// Call this from your OnGUI method.
        /// TEMPORARILY DISABLED - will implement differently after Unity Explorer research.
        /// </summary>
        public void RenderToast()
        {
            // DISABLED: Will research better IL2CPP-compatible approach through Unity Explorer tomorrow
            return;
            
            /*
            if (toastTimer > 0f && !string.IsNullOrEmpty(lastToastMessage))
            {
                // Calculate fade alpha based on remaining time
                float alpha = toastTimer / TOAST_DURATION;
                
                // Apply fade effect to color - AI Limit theme (blue/cyan)
                Color originalColor = UnityEngine.GUI.color;
                UnityEngine.GUI.color = new Color(0.2f, 0.6f, 1.0f, alpha);
                
                // Position toast in top-right corner
                float toastWidth = 300f;
                float toastHeight = 60f;
                Rect toastRect = new Rect(Screen.width - toastWidth - 20, 20, toastWidth, toastHeight);
                
                // Create styled toast box - simplified for IL2CPP compatibility
                UnityEngine.GUI.Box(toastRect, lastToastMessage);
                
                // Restore original color
                UnityEngine.GUI.color = originalColor;
            }
            */
        }

        /// <summary>
        /// Checks if a toast is currently being displayed.
        /// </summary>
        /// <returns>True if a toast is active, false otherwise</returns>
        public bool IsToastActive()
        {
            return toastTimer > 0f;
        }

        /// <summary>
        /// Immediately clears any active toast.
        /// </summary>
        public void ClearToast()
        {
            toastTimer = 0f;
            lastToastMessage = "";
        }

        /// <summary>
        /// Gets the current toast message (if any).
        /// </summary>
        /// <returns>The current toast message, or empty string if none</returns>
        public string GetCurrentMessage()
        {
            return toastTimer > 0f ? lastToastMessage : "";
        }
    }
}
