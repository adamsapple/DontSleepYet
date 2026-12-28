using System.Threading.Tasks;

namespace DontSleepYet.Contracts.Services;

public interface IUpdateConfirmationService
{
    Task<bool> ConfirmAsync(string version);
}
