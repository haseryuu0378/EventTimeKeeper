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
        private UnityWebRequest _loading;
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
            if (!_session.Config.ModEnabled) return;
            if (_busy && Time.realtimeSinceStartup > _timeout) Silence();
            if ((_busy && !_preview) || !_session.Config.AlarmEnabled) return;
            var next = _session.TakeDueAlarm(_session.Elapsed);
            if (next != null) Play(next, false);
        }

        internal void Play(AlarmEntry alarm, bool preview)
        {
            if (!_session.Config.ModEnabled) return;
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
            StartCoroutine(PlayOnce(_files.Resolve(alarm.SoundFile), gain));
        }

        private IEnumerator PlayOnce(string path, float gain)
        {
            yield return LoadAndPlay(path, gain);
            ReleasePlayback();
        }

        private void ReleasePlayback()
        {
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
            ReleaseRequest();
            ReleasePlayback();
        }

        private void ReleaseRequest()
        {
            _loading?.Dispose();
            _loading = null;
        }

        private IEnumerator LoadAndPlay(string path, float gain)
        {
            var fallback = _files.Resolve(SoundFiles.DefaultChime);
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
                    _loading = UnityWebRequestMultimedia.GetAudioClip(url, type);
                    try
                    {
                        yield return _loading.SendWebRequest();
                        if (_loading.result == UnityWebRequest.Result.Success)
                        {
                            try { _source.clip = DownloadHandlerAudioClip.GetContent(_loading); }
                            catch (Exception ex) { Plugin.Log.Warn(ex.Message); }
                        }
                    }
                    finally { ReleaseRequest(); }

                    if (_source.clip != null && _source.clip.loadState != AudioDataLoadState.Failed)
                    {
                        _timeout = Time.realtimeSinceStartup + _source.clip.length + 5f;
                        _source.volume = Mathf.Min(gain, 1f);
                        if (gain > 1f) BoostGameClip(gain);
                        _source.Play();
                        while (_source.isPlaying) yield return null;
                        yield break;
                    }
                    if (_source.clip != null) Destroy(_source.clip);
                    _source.clip = null;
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
                int frames = clip.samples, channels = clip.channels;
                boosted = AudioClip.Create("EventTimeKeeper", frames, channels, clip.frequency, false);
                // Unity offsets are frames, while the managed buffer holds interleaved channels.
                // Use an exact final block so SetData cannot wrap around to the start.
                const int block = 4096;
                var samples = new float[Math.Min(frames, block) * channels];
                for (int offset = 0; offset < frames; offset += block)
                {
                    int count = Math.Min(frames - offset, block) * channels;
                    if (count != samples.Length) samples = new float[count];
                    if (!clip.GetData(samples, offset)) throw new InvalidOperationException("Cannot read alarm data.");
                    for (int i = 0; i < samples.Length; i++)
                        samples[i] = AudioGain.Apply(samples[i], gain);
                    if (!boosted.SetData(samples, offset)) throw new InvalidOperationException("Cannot boost alarm.");
                }
                _source.clip = boosted;
                Destroy(clip);
            }
            catch (Exception ex)
            {
                if (boosted != null) Destroy(boosted);
                Plugin.Log.Warn("Using original alarm at 100%: " + ex.Message);
            }
        }

        private void OnDestroy()
        {
            if (_source != null) Silence();
            else ReleaseRequest();
        }
    }
}
