using CarInsurance.Api.Data;

namespace CarInsurance.Api.Services
{
    public class PolicyExpirationNotifier: IHostedService, IDisposable
    {
        private ILogger<PolicyExpirationNotifier> _logger;
        private IServiceScopeFactory _scopeFactory;
        private Timer? _timer;

        private HashSet<long> _processedPolicyIds = new HashSet<long>();

        public PolicyExpirationNotifier(ILogger<PolicyExpirationNotifier> logger, IServiceScopeFactory scopeFactory)
        {
            this._logger = logger;
            this._scopeFactory = scopeFactory;
        }

        public Task StartAsync(CancellationToken cancellation)
        {
            _logger.LogInformation("Strating...");
            _timer = new Timer(DoWork, null, TimeSpan.Zero, TimeSpan.FromMinutes(30));
            return Task.CompletedTask;
        }

        public void DoWork(object? state)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var now = DateOnly.FromDateTime(DateTime.Now);

                // Find policies that have expired
                var expiredPolicies = dbContext.Policies
                    .Where(p => p.EndDate > DateOnly.MinValue && p.EndDate <= now)
                    .Where(p => !_processedPolicyIds.Contains(p.Id))
                    .ToList();

                foreach (var policy in expiredPolicies)
                {
                    _logger.LogWarning("Insurance policy for Car VIN: {vin} has expired on {endDate}.",
                        dbContext.Cars.Find(policy.CarId)?.Vin, policy.EndDate);

                    _processedPolicyIds.Add(policy.Id);
                }
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping.");
            _timer?.Change(Timeout.Infinite, 0);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }


    }
}
