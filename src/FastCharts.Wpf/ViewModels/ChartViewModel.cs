using System;
using System.Windows.Input;
using FastCharts.Core;
using FastCharts.Core.Primitives;
using FastCharts.Core.Services;
using FastCharts.Wpf.Commands;

namespace FastCharts.Wpf.ViewModels
{
    /// <summary>
    /// ViewModel for the <see cref="Controls.FastChart"/> control, separating presentation commands from the model.
    /// Uses standard <see cref="System.ComponentModel.INotifyPropertyChanged"/> with zero external MVVM dependencies.
    /// </summary>
    public class ChartViewModel : ObservableObject
    {
        private readonly IBehaviorManager _behaviorManager;
        private ChartModel _model;
        private bool _isInitialized;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChartViewModel"/> class with a default behavior manager.
        /// </summary>
        public ChartViewModel(ChartModel model) : this(model, new BehaviorManager())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ChartViewModel"/> class.
        /// </summary>
        public ChartViewModel(ChartModel model, IBehaviorManager behaviorManager)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _behaviorManager = behaviorManager ?? throw new ArgumentNullException(nameof(behaviorManager));
            InitializeCommand = new DelegateCommand(Initialize);
            AutoFitCommand = new DelegateCommand(() => Model.AutoFitDataRange());
        }

        /// <summary>
        /// Gets or sets the chart model driven by this view model.
        /// </summary>
        public ChartModel Model
        {
            get => _model;
            set
            {
                if (value == null)
                {
                    throw new ArgumentNullException(nameof(value));
                }

                if (SetProperty(ref _model, value))
                {
                    IsInitialized = false;
                }
            }
        }

        /// <summary>
        /// Gets a value indicating whether <see cref="InitializeCommand"/> has run.
        /// </summary>
        public bool IsInitialized
        {
            get => _isInitialized;
            private set => SetProperty(ref _isInitialized, value);
        }

        /// <summary>
        /// Gets the command that initializes the chart (behaviors and default ranges).
        /// </summary>
        public ICommand InitializeCommand { get; }

        /// <summary>
        /// Gets the command that fits the visible ranges to the data.
        /// </summary>
        public ICommand AutoFitCommand { get; }

        private void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            _behaviorManager.ConfigureDefaultBehaviors(Model.Behaviors);
            Model.AutoFitDataRange();
            IsInitialized = true;
        }
    }
}
