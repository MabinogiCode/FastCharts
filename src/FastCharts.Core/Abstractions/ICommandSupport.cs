namespace FastCharts.Core.Abstractions
{
    /// <summary>
    /// Interface for objects supporting commands
    /// </summary>
    public interface ICommandSupport
    {
        /// <summary>
        /// Executes the command with the given name and optional parameter.
        /// </summary>
        void ExecuteCommand(string commandName, object? parameter = null);
        /// <summary>
        /// Returns whether the named command can currently run with the given parameter.
        /// </summary>
        bool CanExecuteCommand(string commandName, object? parameter = null);
    }
}