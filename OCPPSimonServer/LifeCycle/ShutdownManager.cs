namespace OCPPSimonServer.LifeCycle
{
    public class ShutdownManager
    {
        private readonly List<Task> _registeredTasks = new();
        private readonly object _lock = new();

        public void Register(Task task)
        {
            lock (_lock)
            {
                _registeredTasks.Add(task);
            }
        }

        public async Task WaitForAllAsync()
        {
            Task[] tasks;
            lock (_lock)
            {
                tasks = _registeredTasks.ToArray();
            }

            await Task.WhenAll(tasks);
        }
    }
}
