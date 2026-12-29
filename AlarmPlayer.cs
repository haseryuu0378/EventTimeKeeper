using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace EventTimeKeeper
{
    // This object stays alive while the menu and its canvas are unloaded.
    internal sealed class AlarmPlayer : MonoBehaviour
    {
        private StopwatchSession _session;
        private SoundFiles _files;
        private AudioSource _source;
        private readonly DeviceOutput _device = new DeviceOutput();
        private bool _preview;
        private bool _busy;
        private float _timeout;

        internal void Initialize(StopwatchSession session, SoundFiles files)
        {
            _session = session;
            _files = files;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0;
            _source.ignoreListenerPause = true;
        }

        private void Update()
        {
            if (_busy && Time.realtimeSinceStartup > _timeout) Silence();
            if (_busy && !_preview) return;
            var next = _session.TakeDueAlarm(_session.Elapsed);
            if (next != null) Play(next, false);
        }

        internal void Play(AlarmEntry alarm, bool preview)
        {
            var gain = _session.PlaybackGain(alarm);
            if (gain <= 0f)
            {
                if (preview) StopPreview();
                return;
            }
            Silence();
            _preview = preview;
            _busy = true;
            _timeout = Time.realtimeSinceStartup + 15f;
            StartCoroutine(PlayOnce(_files.Resolve(alarm.SoundFile), _session.Config.OutputDevice, gain));
        }

        private IEnumerator PlayOnce(string path, string output, float gain)
        {
            yield return LoadAndPlay(path, output, gain);
            ReleasePlayback();
        }

        private void ReleasePlayback()
        {
            _device.Dispose();
            _source.Stop();
            if (_source.clip != null) Destroy(_source.clip);
            _source.clip = null;
            _preview = false;
            _busy = false;
        }

        internal void StopPreview()
        {
            if (_preview) Silence();
        }

        internal void Silence()
        {
            StopAllCoroutines();
            ReleasePlayback();
        }

        private IEnumerator LoadAndPlay(string path, string output, float gain)
        {
            var fallback = _files.Resolve(SoundFiles.DefaultName);
            while (true)
            {
                if (File.Exists(path))
                {
                    var type = AudioType.WAV;
                    switch (Path.GetExtension(path).ToLowerInvariant())
                    {
                        case ".ogg": type = AudioType.OGGVORBIS; break;
                        case ".mp3": type = AudioType.MPEG; break;
                    }
                    var url = new Uri(path).AbsoluteUri;
                    using (var request = UnityWebRequestMultimedia.GetAudioClip(url, type))
                    {
                        yield return request.SendWebRequest();
                        if (request.result == UnityWebRequest.Result.Success)
                        {
                            try
                            {
                                _source.clip = DownloadHandlerAudioClip.GetContent(request);
                            }
                            catch (Exception ex)
                            {
                                Plugin.Log.Warn(ex.Message);
                            }
                            if (_source.clip != null && _source.clip.loadState != AudioDataLoadState.Failed)
                            {
                                _timeout = Time.realtimeSinceStartup + _source.clip.length + 5f;
                                if (string.IsNullOrEmpty(output))
                                {
                                    _source.volume = Mathf.Min(gain, 1f);
                                    if (gain > 1f) BoostGameClip(gain);
                                    _source.Play();
                                    while (_source.isPlaying) yield return null;
                                }
                                else
                                {
                                    PlayOnDevice(_source.clip, output, gain);
                                    while (_device.Playing) yield return null;
                                }
                                yield break;
                            }
                            if (_source.clip != null) Destroy(_source.clip);
                            _source.clip = null;
                        }
                    }
                }
                Plugin.Log.Warn("Could not play " + path);
                if (path == fallback) yield break;
                path = fallback;
            }
        }

        // AudioSource.volume stops at unity gain. Boost only our short alarm clip.
        private void BoostGameClip(float gain)
        {
            var clip = _source.clip;
            AudioClip boosted = null;
            try
            {
                var samples = new float[checked(clip.samples * clip.channels)];
                if (!clip.GetData(samples, 0)) throw new InvalidOperationException("Cannot read alarm data.");
                for (int i = 0; i < samples.Length; i++)
                    samples[i] = DeviceOutput.ApplyGain(samples[i], gain);
                boosted = AudioClip.Create("EventTimeKeeper", clip.samples, clip.channels, clip.frequency, false);
                if (!boosted.SetData(samples, 0)) throw new InvalidOperationException("Cannot boost alarm.");
                _source.clip = boosted;
                Destroy(clip);
            }
            catch (Exception ex)
            {
                if (boosted != null) Destroy(boosted);
                Plugin.Log.Warn("Using original alarm at 100%: " + ex.Message);
            }
        }

        private void PlayOnDevice(AudioClip clip, string output, float gain)
        {
            try
            {
                var samples = new float[checked(clip.samples * clip.channels)];
                if (!clip.GetData(samples, 0)) throw new InvalidOperationException("Cannot read audio samples.");
                _device.Play(output, samples, clip.channels, clip.frequency, gain);
            }
            catch (Exception ex)
            {
                // A missing private output must not redirect the alarm into the game mix.
                Plugin.Log.Warn("Alarm output: " + ex.Message);
            }
        }

        private void OnDestroy()
        {
            if (_source != null) Silence();
        }
    }
}
