using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public interface ITitleExaminationRepository
{
    Task<TitleExamination?> GetByOrderAsync(long orderId);
    Task<TitleExamination?> GetByOrderWithFindingsAsync(long orderId);
    Task<bool> ExistsByOrderAsync(long orderId);
    Task<TitleFinding?> GetFindingAsync(long findingId, long examinationId);
    Task AddAsync(TitleExamination exam);
    Task AddFindingAsync(TitleFinding finding);
    Task SaveAsync();
}
