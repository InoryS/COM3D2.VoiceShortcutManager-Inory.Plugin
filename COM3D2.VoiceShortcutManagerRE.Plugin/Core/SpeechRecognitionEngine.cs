using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine.Windows.Speech;

namespace COM3D2.VoiceShortcutManagerRE.Plugin.Core
{
    public sealed class RecognizedPhraseRecord
    {
        public string Phrase { get; set; }
        public ConfidenceLevel Confidence { get; set; }
        public DateTime Timestamp { get; set; }
        public bool Executed { get; set; }
        public string CommandDisplayName { get; set; }
    }

    /// <summary>
    /// Safe wrapper around UnityEngine.Windows.Speech.KeywordRecognizer and PhraseRecognitionSystem.
    /// Provides full exception protection, clean event unsubscription, configurable confidence,
    /// and a recent recognition ring buffer for UI diagnostics.
    /// </summary>
    public sealed class SpeechRecognitionEngine : IDisposable
    {
        private const int MaxRecentRecords = 15;

        private readonly ManualLogSource _logger;
        private readonly object _historyLock = new object();
        private readonly List<RecognizedPhraseRecord> _recentRecognitions = new List<RecognizedPhraseRecord>(MaxRecentRecords);

        private KeywordRecognizer _recognizer;
        private bool _systemEventsHooked;
        private bool _disposed;

        public event Action<string, ConfidenceLevel> PhraseRecognized;
        public event Action StateChanged;

        public bool IsSupported
        {
            get
            {
                try
                {
                    return PhraseRecognitionSystem.isSupported;
                }
                catch
                {
                    return false;
                }
            }
        }

        public bool IsRunning
        {
            get
            {
                try
                {
                    return _recognizer != null && _recognizer.IsRunning;
                }
                catch
                {
                    return false;
                }
            }
        }

        public SpeechSystemStatus SystemStatus
        {
            get
            {
                try
                {
                    return PhraseRecognitionSystem.Status;
                }
                catch
                {
                    return SpeechSystemStatus.Failed;
                }
            }
        }

        public string LastError { get; private set; }
        public int ActivePhraseCount { get; private set; }
        public ConfidenceLevel CurrentConfidence { get; private set; }
        public string LastRecognizedPhrase { get; private set; }
        public ConfidenceLevel LastRecognizedConfidence { get; private set; }
        public DateTime LastRecognizedTime { get; private set; }

        public List<RecognizedPhraseRecord> RecentRecognitions
        {
            get
            {
                lock (_historyLock)
                {
                    return new List<RecognizedPhraseRecord>(_recentRecognitions);
                }
            }
        }

        public SpeechRecognitionEngine(ManualLogSource logger)
        {
            _logger = logger;
            LastError = string.Empty;
            LastRecognizedPhrase = string.Empty;
            CurrentConfidence = ConfidenceLevel.Medium;
            LastRecognizedConfidence = ConfidenceLevel.Rejected;
            LastRecognizedTime = DateTime.MinValue;

            HookSystemEvents();
        }

        public bool Start(string[] phrases, ConfidenceLevel minConfidence)
        {
            if (_disposed) return false;

            StopInternal(false);
            LastError = string.Empty;
            CurrentConfidence = minConfidence;
            ActivePhraseCount = 0;

            if (!IsSupported)
            {
                LastError = "Windows Speech Recognition is not supported on this system.";
                if (_logger != null) _logger.LogWarning(LastError);
                RaiseStateChanged();
                return false;
            }

            string[] cleaned = CompatHelpers.CleanPhrases(phrases);
            if (cleaned.Length == 0)
            {
                RaiseStateChanged();
                return false;
            }

            try
            {
                _recognizer = new KeywordRecognizer(cleaned, minConfidence);
                _recognizer.OnPhraseRecognized += OnRecognizerPhraseRecognized;
                _recognizer.Start();

                ActivePhraseCount = cleaned.Length;
                if (_logger != null)
                {
                    _logger.LogInfo("Speech recognition started: " + cleaned.Length + " phrases (confidence=" + minConfidence + ").");
                }

                RaiseStateChanged();
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                if (_logger != null)
                {
                    _logger.LogError("Failed to start KeywordRecognizer: " + ex);
                }

                StopInternal(false);
                RaiseStateChanged();
                return false;
            }
        }

        public void Stop()
        {
            StopInternal(true);
        }

        public void RecordRecognitionOutcome(string phrase, ConfidenceLevel confidence, bool executed, string commandDisplayName)
        {
            lock (_historyLock)
            {
                if (_recentRecognitions.Count > 0)
                {
                    RecognizedPhraseRecord latest = _recentRecognitions[0];
                    if (string.Equals(latest.Phrase, phrase, StringComparison.OrdinalIgnoreCase) &&
                        latest.Confidence == confidence)
                    {
                        latest.Executed = executed;
                        latest.CommandDisplayName = commandDisplayName ?? string.Empty;
                        return;
                    }
                }

                AddHistoryRecordLocked(new RecognizedPhraseRecord
                {
                    Phrase = phrase ?? string.Empty,
                    Confidence = confidence,
                    Timestamp = DateTime.Now,
                    Executed = executed,
                    CommandDisplayName = commandDisplayName ?? string.Empty,
                });
            }
        }

        public void ClearHistory()
        {
            lock (_historyLock)
            {
                _recentRecognitions.Clear();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            StopInternal(false);
            UnhookSystemEvents();
        }

        private void StopInternal(bool notify)
        {
            KeywordRecognizer old = _recognizer;
            _recognizer = null;
            ActivePhraseCount = 0;

            if (old != null)
            {
                try
                {
                    old.OnPhraseRecognized -= OnRecognizerPhraseRecognized;
                }
                catch
                {
                    // Ignore
                }

                try
                {
                    if (old.IsRunning)
                    {
                        old.Stop();
                    }
                }
                catch (Exception ex)
                {
                    if (_logger != null) _logger.LogWarning("Error stopping KeywordRecognizer: " + ex.Message);
                }

                try
                {
                    old.Dispose();
                }
                catch (Exception ex)
                {
                    if (_logger != null) _logger.LogWarning("Error disposing KeywordRecognizer: " + ex.Message);
                }
            }

            if (notify)
            {
                RaiseStateChanged();
            }
        }

        private void OnRecognizerPhraseRecognized(PhraseRecognizedEventArgs args)
        {
            string phrase = args.text ?? string.Empty;
            ConfidenceLevel confidence = args.confidence;
            DateTime now = DateTime.Now;

            LastRecognizedPhrase = phrase;
            LastRecognizedConfidence = confidence;
            LastRecognizedTime = now;

            lock (_historyLock)
            {
                AddHistoryRecordLocked(new RecognizedPhraseRecord
                {
                    Phrase = phrase,
                    Confidence = confidence,
                    Timestamp = now,
                    Executed = false,
                    CommandDisplayName = string.Empty,
                });
            }

            Action<string, ConfidenceLevel> handler = PhraseRecognized;
            if (handler != null)
            {
                try
                {
                    handler(phrase, confidence);
                }
                catch (Exception ex)
                {
                    if (_logger != null)
                    {
                        _logger.LogError("Unhandled exception in PhraseRecognized handler for \"" + phrase + "\": " + ex);
                    }
                }
            }
        }

        private void AddHistoryRecordLocked(RecognizedPhraseRecord record)
        {
            _recentRecognitions.Insert(0, record);
            while (_recentRecognitions.Count > MaxRecentRecords)
            {
                _recentRecognitions.RemoveAt(_recentRecognitions.Count - 1);
            }
        }

        private void HookSystemEvents()
        {
            if (_systemEventsHooked) return;
            try
            {
                if (!PhraseRecognitionSystem.isSupported) return;
                PhraseRecognitionSystem.OnError += OnSystemError;
                PhraseRecognitionSystem.OnStatusChanged += OnSystemStatusChanged;
                _systemEventsHooked = true;
            }
            catch
            {
                _systemEventsHooked = false;
            }
        }

        private void UnhookSystemEvents()
        {
            if (!_systemEventsHooked) return;
            _systemEventsHooked = false;
            try
            {
                PhraseRecognitionSystem.OnError -= OnSystemError;
                PhraseRecognitionSystem.OnStatusChanged -= OnSystemStatusChanged;
            }
            catch
            {
                // Ignore
            }
        }

        private void OnSystemError(SpeechError errorCode)
        {
            LastError = "SpeechSystem error: " + errorCode;
            if (_logger != null) _logger.LogError(LastError);
            RaiseStateChanged();
        }

        private void OnSystemStatusChanged(SpeechSystemStatus status)
        {
            if (_logger != null) _logger.LogDebug("SpeechSystem status changed: " + status);
            if (status == SpeechSystemStatus.Failed)
            {
                LastError = "Windows Speech Recognition system entered Failed state.";
            }
            RaiseStateChanged();
        }

        private void RaiseStateChanged()
        {
            Action handler = StateChanged;
            if (handler != null)
            {
                try
                {
                    handler();
                }
                catch (Exception ex)
                {
                    if (_logger != null) _logger.LogError("Error in SpeechRecognitionEngine.StateChanged: " + ex);
                }
            }
        }
    }
}
