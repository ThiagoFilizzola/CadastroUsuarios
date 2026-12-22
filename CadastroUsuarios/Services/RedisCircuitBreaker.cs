using Serilog.Core;

namespace CadastroUsuarios.Services
{
    public class RedisCircuitBreaker
    {
        private  CircuitState _state;
        private  int _failureCount;
        private  DateTime _openedAt;
        private readonly object _lock = new object();
        private bool _probeInProgress;

        private readonly ILogger<RedisCircuitBreaker> _logger;
        public enum CircuitState
        {
            Closed,
            Open,
            HalfOpen
        }

        public RedisCircuitBreaker(ILogger<RedisCircuitBreaker> logger)
        {
            _state = CircuitState.Closed;
            _logger = logger;
        }

        public void RegisterFailure()
        {
            lock (_lock) 
            {
                if (_state == CircuitState.Open)
                {
                    return;
                }

                if(_state == CircuitState.HalfOpen)
                {
                    _state = CircuitState.Open;
                    _openedAt = DateTime.UtcNow;
                    _probeInProgress = false;

                    _logger.LogWarning(
    "Circuit Breaker voltou para Open após falha no teste HalfOpen.");

                    return;
                }

                _failureCount++;
                _logger.LogWarning("Circuit Breaker failures: {FailureCount}", _failureCount);

                if (_failureCount >= 3)
                {
                    _state = CircuitState.Open;
                    _openedAt = DateTime.UtcNow;
                    _probeInProgress = false;
                }
            }
        }

        public void RegisterSuccess()
        {
            lock (_lock)
            {
                _state = CircuitState.Closed;
                _failureCount = 0;
                _probeInProgress = false;

                _logger.LogInformation("Circuit Breaker voltou para Closed após sucesso.");
            }
        }

        public bool CanExecute()
        {
            lock(_lock)
            {
                if (_state == CircuitState.Closed)
                {
                    return true;
                }

                if(_state == CircuitState.Open)
                {
                    var timeSpent = DateTime.UtcNow - _openedAt;
                    if (timeSpent < TimeSpan.FromSeconds(30))
                    {
                        return false;
                    }
                    else
                    {
                        _state = CircuitState.HalfOpen;
                        _probeInProgress = true;
                        return true;
                    }
                }

                if(_state == CircuitState.HalfOpen)
                {
                    if(_probeInProgress == true)
                    {
                        return false;
                    }
                    else
                    {
                        _probeInProgress = true;
                        return true;
                    }
                }
                return false;
            }

        }
    }
}
