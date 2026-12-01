using System;
using System.IO;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TallyJ.Code;
using TallyJ.Code.Session;
using TallyJ.Code.UnityRelated;
using TallyJ.EF;
using Tests.Support;

namespace Tests.BusinessTests
{
  [TestClass]
  public class RequireElectionPolicyTests
  {
    private IPrincipal _previousPrincipal;
    private HttpContext _previousContext;

    [TestInitialize]
    public void Init()
    {
      UnityInstance.Reset();
      _previousPrincipal = Thread.CurrentPrincipal;
      _previousContext = HttpContext.Current;
      Thread.CurrentPrincipal = new ClaimsPrincipal(new ClaimsIdentity());
      HttpContext.Current = null;
    }

    [TestCleanup]
    public void Cleanup()
    {
      Thread.CurrentPrincipal = _previousPrincipal;
      HttpContext.Current = _previousContext;
    }

    [TestMethod]
    public void No_election_fails_without_writing_the_response()
    {
      UserSession.CurrentContext.Items[ItemKey.CurrentElection] = null;
      UserSession.CurrentElectionGuid = Guid.Empty;

      var response = new HttpResponse(new StringWriter());
      HttpContext.Current = new HttpContext(new HttpRequest("", "http://localhost/", ""), response);

      var result = new RequireElectionPolicy().Enforce(null);

      result.ViolationOccured.ShouldEqual(true);
      result.Message.ShouldEqual("Election must be selected");
      response.StatusCode.ShouldEqual(200);
      Assert.IsNull(response.RedirectLocation);
    }

    [TestMethod]
    public void Selected_election_is_allowed()
    {
      var electionGuid = Guid.NewGuid();
      // Setting CurrentElectionGuid clears the page cache, so store the election after the guid.
      UserSession.CurrentElectionGuid = electionGuid;
      ItemKey.CurrentElection.SetInPageItems(new Election
      {
        ElectionGuid = electionGuid,
        Name = "Test election"
      });

      var result = new RequireElectionPolicy().Enforce(null);

      result.ViolationOccured.ShouldEqual(false);
    }

    [TestMethod]
    public void Known_teller_is_sent_to_the_election_list()
    {
      // Same shape as AccountController.LogOn: UserName claim, no name claim.
      // IsLoggedInTeller is false here, which is the UAT miss.
      SignIn(new[]
      {
        new Claim("UserName", "admin"),
        new Claim("UniqueID", "A:admin"),
        new Claim("IsKnownTeller", "true")
      });
      UserSession.IsKnownTeller = true;

      UserSession.IsLoggedInTeller.ShouldEqual(false);

      var result = Handle();

      result.Url.ShouldEqual("~/Dashboard/ElectionList");
    }

    [TestMethod]
    public void Anonymous_visitor_is_sent_home()
    {
      var result = Handle();

      result.Url.ShouldEqual("~/");
    }

    [TestMethod]
    public void Guest_teller_is_sent_home()
    {
      // A name claim makes IsLoggedInTeller true. The election list still
      // requires a known teller, so a guest goes home.
      SignIn(new[]
      {
        new Claim("UserName", "T:guest"),
        new Claim("IsGuestTeller", "true"),
        new Claim("UniqueID", "T:guest"),
        new Claim(ClaimTypes.Name, "T:guest")
      });
      UserSession.IsGuestTeller = true;

      UserSession.IsLoggedInTeller.ShouldEqual(true);
      UserSession.IsKnownTeller.ShouldEqual(false);

      var result = Handle();

      result.Url.ShouldEqual("~/");
    }

    [TestMethod]
    public void Voter_is_sent_home()
    {
      SignIn(new[]
      {
        new Claim("UniqueID", "V:voter@example.com"),
        new Claim("VoterId", "voter@example.com"),
        new Claim("VoterIdType", "Email"),
        new Claim("IsVoter", "true")
      });

      UserSession.IsVoter.ShouldEqual(true);
      UserSession.IsKnownTeller.ShouldEqual(false);

      var result = Handle();

      result.Url.ShouldEqual("~/");
    }

    private static void SignIn(Claim[] claims)
    {
      var identity = new ClaimsIdentity(claims, "ApplicationCookie");
      var principal = new ClaimsPrincipal(identity);
      Thread.CurrentPrincipal = principal;
      var context = new HttpContext(new HttpRequest("", "http://localhost/", ""), new HttpResponse(new StringWriter()));
      context.User = principal;
      HttpContext.Current = context;
    }

    private static RedirectResult Handle()
    {
      var result = new RequireElectionPolicyViolationHandler().Handle(null) as RedirectResult;
      Assert.IsNotNull(result);
      return result;
    }
  }
}
