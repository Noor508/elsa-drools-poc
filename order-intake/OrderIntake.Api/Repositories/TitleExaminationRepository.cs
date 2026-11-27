using Microsoft.EntityFrameworkCore;
using OrderIntake.Api.Data;
using OrderIntake.Api.Models;

namespace OrderIntake.Api.Repositories;

public class TitleExaminationRepository(AppDbContext db) : ITitleExaminationRepository
{
    public Task<TitleExamination?> GetByOrderAsync(long orderId) =>
        db.TitleExaminations.FirstOrDefaultAsync(x => x.OrderId == orderId);

    public Task<TitleExamination?> GetByOrderWithFindingsAsync(long orderId) =>
        db.TitleExaminations.Include(x => x.Findings).FirstOrDefaultAsync(x => x.OrderId == orderId);

    public Task<bool> ExistsByOrderAsync(long orderId) =>
        db.TitleExaminations.AnyAsync(x => x.OrderId == orderId);

    public Task<TitleFinding?> GetFindingAsync(long findingId, long examinationId) =>
        db.TitleFindings.FirstOrDefaultAsync(f => f.Id == findingId && f.ExaminationId == examinationId);

    public async Task AddAsync(TitleExamination exam) => await db.TitleExaminations.AddAsync(exam);

    public async Task AddFindingAsync(TitleFinding finding) => await db.TitleFindings.AddAsync(finding);

    public Task SaveAsync() => db.SaveChangesAsync();
}
