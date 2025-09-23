using fraudRuleEngineService.DTOs;

namespace fraudRuleEngineService.Interfaces
{
    public interface ISystemStatusService
    {
        Task<SystemStatusDto> GetSystemStatusAsync();
    }
}