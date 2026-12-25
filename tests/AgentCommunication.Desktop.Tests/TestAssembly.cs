using Xunit;

// Мова вікна — одна на процес (DefaultThreadCurrentUICulture), тож тести різними мовами не можуть іти паралельно.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
