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
    public void Logged_in_teller_is_sent_to_the_election_list()
    {
      var identity = new ClaimsIdentity(new[] { new Claim("UserName", "teller") }, "Test");
      Thread.CurrentPrincipal = new ClaimsPrincipal(identity);
      var context = new HttpContext(new HttpRequest("", "http://localhost/", ""), new HttpResponse(new StringWriter()));
      context.User = new GenericPrincipal(new GenericIdentity("teller"), new string[0]);
      HttpContext.Current = context;

      var result = new RequireElectionPolicyViolationHandler().Handle(null) as RedirectResult;

      Assert.IsNotNull(result);
      result.Url.ShouldEqual("~/Dashboard/ElectionList");
    }

    [TestMethod]
    public void Anyone_else_is_sent_home()
    {
      var result = new RequireElectionPolicyViolationHandler().Handle(null) as RedirectResult;

      Assert.IsNotNull(result);
      result.Url.ShouldEqual("~/");
    }
  }
}
