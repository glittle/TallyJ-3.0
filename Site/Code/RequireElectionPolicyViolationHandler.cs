using System.Web.Mvc;
using FluentSecurity;
using TallyJ.Code.Session;

namespace TallyJ.Code
{
  public class RequireElectionPolicyViolationHandler : IPolicyViolationHandler
  {
    public ActionResult Handle(PolicyViolationException exception)
    {
      // Account holders are known tellers. That session flag is what opens
      // Dashboard/ElectionList. Guest tellers, voters, and anonymous visitors
      // cannot use that list, so they go home.
      // IsLoggedInTeller stays false for an account holder: the sign-in cookie
      // carries a UserName claim and no name claim, so Identity.Name is empty.
      // RedirectResult resolves "~/" when MVC executes it, and does not end the response.
      var url = UserSession.IsKnownTeller ? "~/Dashboard/ElectionList" : "~/";
      return new RedirectResult(url);
    }
  }
}
