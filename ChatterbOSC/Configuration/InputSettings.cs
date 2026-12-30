using System;
using System.Collections.Generic;
using System.Text;

namespace ChatterbOSC.Configuration
{
    public class InputSettings
    {
        private bool _globalKeywordDetection = true;
        private bool _globalGestureDetection = false;
        private bool? _avatarKeywordDetection = null;
        private bool? _avatarGestureDetection = null;

        public bool GlobalKeywordDetection
        {
            get => _globalKeywordDetection;

            set
            {
                if (_globalKeywordDetection == value) return;

                bool wasEnabled = KeywordDetectionEnabled;

                _globalKeywordDetection = value;

                if (wasEnabled != KeywordDetectionEnabled) KeywordDetectionChanged?.Invoke(KeywordDetectionEnabled);
            }
        }

        public bool GlobalGestureDetection
        {
            get => _globalGestureDetection;

            set
            {
                if (_globalGestureDetection == value) return;

                bool wasEnabled = GestureDetectionEnabled;

                _globalGestureDetection = value;

                if (wasEnabled != GestureDetectionEnabled) GestureDetectionChanged?.Invoke(GestureDetectionEnabled);
            }
        }

        public bool? AvatarKeywordDetection
        {
            get => _avatarKeywordDetection;

            set
            {
                if (_avatarKeywordDetection == value) return;

                bool wasEnabled = KeywordDetectionEnabled;

                _avatarKeywordDetection = value;

                if (wasEnabled != KeywordDetectionEnabled) KeywordDetectionChanged?.Invoke(KeywordDetectionEnabled);
            }
        }

        public bool? AvatarGestureDetection
        {
            get => _avatarGestureDetection;

            set
            {
                if (_avatarGestureDetection == value) return;

                bool wasEnabled = GestureDetectionEnabled;

                _avatarGestureDetection = value;

                if (wasEnabled != GestureDetectionEnabled) GestureDetectionChanged?.Invoke(GestureDetectionEnabled);

            }
        }
        public bool KeywordDetectionEnabled => _avatarKeywordDetection ?? _globalKeywordDetection;
        public bool GestureDetectionEnabled => _avatarGestureDetection ?? _globalGestureDetection;
        public event Action<bool>? KeywordDetectionChanged;
        public event Action<bool>? GestureDetectionChanged;
    }
}
