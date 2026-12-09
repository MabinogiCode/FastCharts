using System;
using System.ComponentModel;
using System.Windows.Input;
using ReactiveUI;
using FastCharts.Core;
using FastCharts.Core.Services;

namespace FastCharts.Wpf.ViewModels
{
    /// <summary>
    /// ViewModel pour le contrôle FastChart, séparant la logique métier de la présentation
    /// Provides WPF-specific collections and bindings for annotations
    /// </summary>
    public class ChartViewModel : ReactiveObject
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
            InitializeCommands();
        }

        /// <summary>
        /// Gets or sets the chart model driven by this view model.
        /// </summary>
        public ChartModel Model
        {
            get => _model;
            set => this.RaiseAndSetIfChanged(ref _model, value);
        }

        /// <summary>
        /// Gets a value indicating whether <see cref="InitializeCommand"/> has run.
        /// </summary>
        public bool IsInitialized
        {
            get => _isInitialized;
            private set => this.RaiseAndSetIfChanged(ref _isInitialized, value);
        }

        /// <summary>
        /// Gets the command that initializes the chart (behaviors and default ranges).
        /// </summary>
        public ICommand InitializeCommand { get; private set; } = null!;
        /// <summary>
        /// Gets the command that fits the visible ranges to the data.
        /// </summary>
        public ICommand AutoFitCommand { get; private set; } = null!;

        private void InitializeCommands()
        {
            InitializeCommand = ReactiveCommand.Create(Initialize);
            AutoFitCommand = ReactiveCommand.Create(() => Model.AutoFitDataRange());
        }

        private void Initialize()
        {
            if (IsInitialized)
            {
                return;
            }

            // Configuration des comportements par défaut via le service
            _behaviorManager.ConfigureDefaultBehaviors(Model.Behaviors);

            Model.AutoFitDataRange();
            IsInitialized = true;
        }
    }
}