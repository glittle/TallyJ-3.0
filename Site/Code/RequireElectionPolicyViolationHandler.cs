using System.Web.Mvc;
using FluentSecurity;
using TallyJ.Code.Session;

namespace TallyJ.Code
{
  public class RequireElectionPolicyViolationHandler : IPolicyViolationHandler
  {
    public ActionResult Handle(PolicyViolationException exception)
    {
      // Logged-in tellers choose an election. Anyone else goes to the home page.
      // RedirectResult resolves "~/" when MVC executes it, and does not end the response.
      var url = UserSession.IsLoggedInTeller ? "~/Dashboard/ElectionList" : "~/";
      return new RedirectResult(url);
    }
  }
}
