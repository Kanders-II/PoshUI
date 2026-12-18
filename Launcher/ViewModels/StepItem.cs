// Copyright (c) 2025 Kanders-II. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;

namespace Launcher.ViewModels
{
    /// <summary>
    /// Represents a single step item in the wizard navigation
    /// </summary>
    public class StepItem : INotifyPropertyChanged
    {
        public int StepNumber { get; set; }
        public string Title { get; set; }
        
        /// <summary>
        /// Command to navigate to this step (used in dashboard mode for sidebar icon clicks)
        /// </summary>
        public ICommand NavigateCommand { get; set; }
        
        private bool _isCompleted;
        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted == value) return;
                _isCompleted = value;
                OnPropertyChanged(nameof(IsCompleted));
            }
        }
        
        private bool _isCurrent;
        public bool IsCurrent
        {
            get => _isCurrent;
            set
            {
                if (_isCurrent == value) return;
                _isCurrent = value;
                OnPropertyChanged(nameof(IsCurrent));
            }
        }
        
        private bool _isValid;
        public bool IsValid
        {
            get => _isValid;
            set
            {
                if (_isValid == value) return;
                _isValid = value;
                OnPropertyChanged(nameof(IsValid));
            }
        }
        
        public string IconGlyph { get; set; }  // Fluent icon glyph for this step
        public string IconPath { get; set; }   // File path to colored PNG icon for this step
        
        /// <summary>
        /// Returns true if IconGlyph is set (for XAML binding)
        /// </summary>
        public bool HasIconGlyph => !string.IsNullOrEmpty(IconGlyph);
        
        /// <summary>
        /// Returns true if IconPath is set (colored PNG icon for XAML binding)
        /// </summary>
        public bool HasIconPath => !string.IsNullOrEmpty(IconPath);
        
        public bool ShowConnector { get; set; }

        /// <summary>A page kept out of the navigation (Add-UICanvasPage -Hidden); ParentTitle is the page whose item is
        /// marked current while this one shows.</summary>
        public bool IsHidden { get; set; }
        public string ParentTitle { get; set; }
        public System.Windows.Visibility NavVisibility { get { return IsHidden ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible; } }
        public string Tag { get; set; }

        /// <summary>A short text on the item (Set-UICanvasPageBadge): a count, or a word. Empty: no badge. BadgeKind
        /// picks its colour: '' (accent), 'success', 'warning' or 'error'.</summary>
        private string _badge;
        public string Badge
        {
            get { return _badge; }
            set { if (_badge == value) return; _badge = value; OnPropertyChanged(nameof(Badge)); OnPropertyChanged(nameof(HasBadge)); }
        }
        public bool HasBadge { get { return !string.IsNullOrEmpty(_badge); } }
        private string _badgeKind = "";
        public string BadgeKind
        {
            get { return _badgeKind; }
            set { var v = value ?? ""; if (_badgeKind == v) return; _badgeKind = v; OnPropertyChanged(nameof(BadgeKind)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
