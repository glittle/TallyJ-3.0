using FluentSecurity;
using FluentSecurity.Policy;
using TallyJ.Code.Session;

namespace TallyJ.Code
{
  public class RequireElectionPolicy : ISecurityPolicy
  {
    #region ISecurityPolicy Members

    public PolicyResult Enforce(ISecurityContext context)
    {
      // if logged in and does have a current election, okay
      if (UserSession.CurrentElection != null)
      {
        return PolicyResult.CreateSuccessResult(this);
      }

      // Do not redirect here. Response.Redirect ends the response, and FluentSecurity
      // still treats the failure as an exception. The error handlers then try to set
      // status 500 after those headers have already been sent.
      return PolicyResult.CreateFailureResult(this, "Election must be selected");
    }

    #endregion
  }
}