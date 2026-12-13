using Sakan.BLL.ModelVM.Trust;

namespace Sakan.BLL.Service.Abstraction
{
    public interface IUserTrustService
    {
        (bool Success, string Message, List<UserDisputeVM> Data) GetMine(string userId);
        (bool Success, string Message, UserDisputeVM? Data) GetDetails(string userId, int disputeId);
        (bool Success, string Message) CreateIssue(string userId, NewIssueVM vm);
        (bool Success, string Message) CreateDamageClaim(string userId, NewDamageClaimVM vm);
        (bool Success, string Message) Respond(string userId, int disputeId, string response);
        (bool Success, string Message) AddEvidence(string userId, int disputeId, Stream content, string fileName, long length);
        (bool Success, string Message, Stream? Data, string ContentType, string FileName) OpenEvidence(string userId, int evidenceId);
    }
}
