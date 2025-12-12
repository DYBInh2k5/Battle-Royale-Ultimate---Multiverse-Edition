using UnityEngine;
using Mirror;
using System.Collections;

namespace BattleRoyale.Weather
{
    public class WeatherSystem : NetworkBehaviour
    {
        [Header("Weather Settings")]
        public WeatherType currentWeather = WeatherType.Clear;
        public float weatherDuration = 300f; // 5 minutes
        public float transitionDuration = 30f; // 30 seconds
        
        [Header("Rain")]
        public ParticleSystem rainParticles;
        public AudioSource rainAudio;
        public float rainIntensity = 1f;
        public float rainVisibilityReduction = 0.3f;
        
        [Header("Fog")]
        public float fogDensity = 0.02f;
        public Color fogColor = Color.gray;
        public float fogVisibilityRange = 50f;
        
        [Header("Storm")]
        public ParticleSystem lightningEffect;
        public AudioSource thunderAudio;
        public AudioClip[] thunderSounds;
        public Light lightningLight;
        public float stormIntensity = 1f;
        
        [Header("Snow")]
        public ParticleSystem snowParticles;
        public float snowIntensity = 1f;
        public float snowMovementPenalty = 0.7f;
        
        [Header("Wind")]
        public AudioSource windAudio;
        public float windStrength = 1f;
        public Vector3 windDirection = Vector3.forward;
        
        [Header("Day/Night Cycle")]
        public Light sunLight;
        public Gradient sunColor;
        public AnimationCurve sunIntensity;
        public float dayDuration = 1200f; // 20 minutes
        
        [SyncVar(hook = nameof(OnWeatherChanged))]
        private WeatherType networkWeather;
        
        [SyncVar(hook = nameof(OnTimeChanged))]
        private float timeOfDay = 0.5f; // 0 = midnight, 0.5 = noon, 1 = midnight
        
        private float weatherTimer = 0f;
        private float dayTimer = 0f;
        private bool isTransitioning = false;
        
        // Weather effects on gameplay
        private float originalFogDensity;
        private Color originalFogColor;
        
        void Start()
        {
            // Store original fog settings
            originalFogDensity = RenderSettings.fogDensity;
            originalFogColor = RenderSettings.fogColor;
            
            if (isServer)
            {
                StartCoroutine(WeatherUpdateLoop());
                StartCoroutine(DayNightCycle());
            }
            
            // Initialize weather
            ApplyWeatherEffects(currentWeather, 1f);
        }
        
        IEnumerator WeatherUpdateLoop()
        {
            while (true)
            {
                weatherTimer += Time.deltaTime;
                
                if (weatherTimer >= weatherDuration && !isTransitioning)
                {
                    StartCoroutine(TransitionWeather());
                }
                
                yield return new WaitForSeconds(1f);
            }
        }
        
        IEnumerator DayNightCycle()
        {
            while (true)
            {
                dayTimer += Time.deltaTime;
                timeOfDay = (dayTimer % dayDuration) / dayDuration;
                
                UpdateDayNightLighting();
                
                yield return new WaitForSeconds(1f);
            }
        }
        
        IEnumerator TransitionWeather()
        {
            isTransitioning = true;
            
            // Choose random new weather
            WeatherType newWeather = (WeatherType)Random.Range(0, System.Enum.GetValues(typeof(WeatherType)).Length);
            
            // Transition gradually
            float transitionTimer = 0f;
            WeatherType oldWeather = currentWeather;
            
            while (transitionTimer < transitionDuration)
            {
                transitionTimer += Time.deltaTime;
                float t = transitionTimer / transitionDuration;
                
                // Blend weather effects
                BlendWeatherEffects(oldWeather, newWeather, t);
                
                yield return null;
            }
            
            // Set new weather
            currentWeather = newWeather;
            networkWeather = newWeather;
            ApplyWeatherEffects(currentWeather, 1f);
            
            weatherTimer = 0f;
            isTransitioning = false;
            
            // Notify players
            RpcWeatherChanged(currentWeather);
        }
        
        void BlendWeatherEffects(WeatherType from, WeatherType to, float t)
        {
            // This is a simplified blend - in practice you'd blend all parameters
            if (from == WeatherType.Clear && to == WeatherType.Rain)
            {
                SetRainIntensity(t);
            }
            else if (from == WeatherType.Rain && to == WeatherType.Clear)
            {
                SetRainIntensity(1f - t);
            }
            // Add more blending logic for other weather types
        }
        
        void ApplyWeatherEffects(WeatherType weather, float intensity)
        {
            // Reset all effects first
            ResetWeatherEffects();
            
            switch (weather)
            {
                case WeatherType.Clear:
                    ApplyClearWeather();
                    break;
                case WeatherType.Rain:
                    ApplyRainWeather(intensity);
                    break;
                case WeatherType.Fog:
                    ApplyFogWeather(intensity);
                    break;
                case WeatherType.Storm:
                    ApplyStormWeather(intensity);
                    break;
                case WeatherType.Snow:
                    ApplySnowWeather(intensity);
                    break;
            }
        }
        
        void ResetWeatherEffects()
        {
            // Reset particles
            if (rainParticles != null) rainParticles.Stop();
            if (snowParticles != null) snowParticles.Stop();
            
            // Reset audio
            if (rainAudio != null) rainAudio.Stop();
            if (windAudio != null) windAudio.Stop();
            
            // Reset fog
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fogColor = originalFogColor;
            
            // Reset lightning
            if (lightningLight != null) lightningLight.enabled = false;
        }
        
        void ApplyClearWeather()
        {
            // Clear weather - minimal effects
            RenderSettings.fogDensity = 0.001f;
        }
        
        void ApplyRainWeather(float intensity)
        {
            SetRainIntensity(intensity);
            
            // Reduce visibility
            RenderSettings.fogDensity = originalFogDensity + (rainVisibilityReduction * intensity);
            
            // Play rain audio
            if (rainAudio != null)
            {
                rainAudio.volume = intensity * 0.5f;
                if (!rainAudio.isPlaying) rainAudio.Play();
            }
        }
        
        void ApplyFogWeather(float intensity)
        {
            RenderSettings.fogDensity = fogDensity * intensity;
            RenderSettings.fogColor = Color.Lerp(originalFogColor, fogColor, intensity);
            
            // Fog affects weapon range and visibility
            NotifyPlayersOfVisibilityChange(fogVisibilityRange * (1f - intensity));
        }
        
        void ApplyStormWeather(float intensity)
        {
            // Apply rain effects
            ApplyRainWeather(intensity);
            
            // Add lightning
            StartCoroutine(LightningEffects(intensity));
            
            // Strong wind
            if (windAudio != null)
            {
                windAudio.volume = intensity;
                if (!windAudio.isPlaying) windAudio.Play();
            }
        }
        
        void ApplySnowWeather(float intensity)
        {
            if (snowParticles != null)
            {
                var emission = snowParticles.emission;
                emission.rateOverTime = snowIntensity * intensity * 100f;
                
                if (!snowParticles.isPlaying) snowParticles.Play();
            }
            
            // Snow affects movement speed
            NotifyPlayersOfMovementChange(snowMovementPenalty);
        }
        
        void SetRainIntensity(float intensity)
        {
            if (rainParticles != null)
            {
                var emission = rainParticles.emission;
                emission.rateOverTime = rainIntensity * intensity * 1000f;
                
                if (intensity > 0 && !rainParticles.isPlaying)
                {
                    rainParticles.Play();
                }
                else if (intensity <= 0 && rainParticles.isPlaying)
                {
                    rainParticles.Stop();
                }
            }
        }
        
        IEnumerator LightningEffects(float intensity)
        {
            while (currentWeather == WeatherType.Storm)
            {
                // Random lightning strikes
                yield return new WaitForSeconds(Random.Range(5f, 15f) / intensity);
                
                if (lightningLight != null)
                {
                    StartCoroutine(LightningFlash());
                }
                
                // Thunder sound
                if (thunderAudio != null && thunderSounds.Length > 0)
                {
                    AudioClip thunder = thunderSounds[Random.Range(0, thunderSounds.Length)];
                    thunderAudio.PlayOneShot(thunder);
                }
                
                // Lightning particle effect
                if (lightningEffect != null)
                {
                    lightningEffect.Play();
                }
            }
        }
        
        IEnumerator LightningFlash()
        {
            lightningLight.enabled = true;
            lightningLight.intensity = Random.Range(2f, 5f);
            
            yield return new WaitForSeconds(0.1f);
            
            lightningLight.enabled = false;
        }
        
        void UpdateDayNightLighting()
        {
            if (sunLight == null) return;
            
            // Update sun rotation (sunrise to sunset)
            float sunAngle = (timeOfDay - 0.25f) * 360f; // -90 to 270 degrees
            sunLight.transform.rotation = Quaternion.Euler(sunAngle, 30f, 0f);
            
            // Update sun color and intensity
            sunLight.color = sunColor.Evaluate(timeOfDay);
            sunLight.intensity = sunIntensity.Evaluate(timeOfDay);
            
            // Update ambient lighting
            RenderSettings.ambientIntensity = Mathf.Clamp01(sunIntensity.Evaluate(timeOfDay) + 0.2f);
        }
        
        void NotifyPlayersOfVisibilityChange(float newRange)
        {
            RpcVisibilityChanged(newRange);
        }
        
        void NotifyPlayersOfMovementChange(float speedMultiplier)
        {
            RpcMovementChanged(speedMultiplier);
        }
        
        [ClientRpc]
        void RpcWeatherChanged(WeatherType newWeather)
        {
            UIManager.Instance?.ShowWeatherNotification(newWeather);
        }
        
        [ClientRpc]
        void RpcVisibilityChanged(float newRange)
        {
            // Notify weapon systems of new effective range
            var weaponSystems = FindObjectsOfType<WeaponSystem>();
            foreach (var weapon in weaponSystems)
            {
                if (weapon.isLocalPlayer)
                {
                    // Reduce weapon effective range in fog/rain
                    // Implementation depends on weapon system
                }
            }
        }
        
        [ClientRpc]
        void RpcMovementChanged(float speedMultiplier)
        {
            // Notify player controllers of movement speed change
            var players = FindObjectsOfType<PlayerController>();
            foreach (var player in players)
            {
                if (player.isLocalPlayer)
                {
                    // Apply movement penalty
                    player.walkSpeed *= speedMultiplier;
                    player.runSpeed *= speedMultiplier;
                }
            }
        }
        
        void OnWeatherChanged(WeatherType oldWeather, WeatherType newWeather)
        {
            currentWeather = newWeather;
            ApplyWeatherEffects(newWeather, 1f);
        }
        
        void OnTimeChanged(float oldTime, float newTime)
        {
            timeOfDay = newTime;
            UpdateDayNightLighting();
        }
        
        // Public methods for external control
        [Server]
        public void ForceWeather(WeatherType weather)
        {
            currentWeather = weather;
            networkWeather = weather;
            ApplyWeatherEffects(weather, 1f);
            weatherTimer = 0f;
        }
        
        [Server]
        public void SetTimeOfDay(float time)
        {
            timeOfDay = Mathf.Clamp01(time);
            dayTimer = timeOfDay * dayDuration;
        }
        
        public float GetVisibilityMultiplier()
        {
            switch (currentWeather)
            {
                case WeatherType.Fog:
                    return 0.3f;
                case WeatherType.Rain:
                case WeatherType.Storm:
                    return 0.7f;
                case WeatherType.Snow:
                    return 0.8f;
                default:
                    return 1f;
            }
        }
        
        public float GetMovementMultiplier()
        {
            switch (currentWeather)
            {
                case WeatherType.Snow:
                    return snowMovementPenalty;
                case WeatherType.Storm:
                    return 0.9f;
                default:
                    return 1f;
            }
        }
    }
    
    public enum WeatherType
    {
        Clear,
        Rain,
        Fog,
        Storm,
        Snow
    }
}