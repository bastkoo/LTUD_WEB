using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Reflection;
using System.Runtime.CompilerServices;
using Dapper;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.DataLayer.SQLServer;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.WebApp.Controllers;
using SLib23T1080004.WebApp.Models;

int passed = 0;
void Check(bool value, string message)
{
    if (!value) throw new Exception("FAILED: " + message);
    passed++;
}
async Task Reject(Func<Task> action, string message)
{
    try { await action(); }
    catch (Exception ex) when (ex is ValidationException or InvalidOperationException or ArgumentOutOfRangeException)
    { passed++; return; }
    throw new Exception("FAILED: " + message);
}
var repository = new MemberStub();
var typeRepository = DispatchProxy.Create<IMemberTypeRepository, MemberTypeStub>();
var clock = new FixedClock(new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero));
var service = new MemberService(repository, typeRepository, clock);
var today = new DateOnly(2026, 11, 24);
Member Input() => new() { MemberCode = "DG-01", FullName = "Nguyễn Văn An", MemberTypeId = 1, Gender = "Male" };
Check(typeof(MemberDTO).BaseType == typeof(Member), "MemberDTO inherits all Member fields");
Check(!typeof(IMemberRepository).GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommonRepository<>)), "Repository does not inherit common CRUD");
var defaults = service.CreateDefaults();
Check(defaults.ExpiredAt == today.AddYears(1) && defaults.MemberStatus == "Active", "Default card is active for one year");
Check(service.CalculateRenewalDate(today.AddMonths(3)) == today.AddMonths(3).AddYears(1), "Renew a valid card from old expiry");
Check(service.CalculateRenewalDate(today.AddDays(-5)) == today.AddYears(1), "Renew expired card from today");
Check(service.CalculateRenewalDate(null) == today.AddYears(1), "Renew card without expiry from today");
Check(service.CalculateRenewalDate(today) == today.AddYears(1), "Renew card expiring today");
var leapService = new MemberService(repository, typeRepository, new FixedClock(new DateTimeOffset(2024, 2, 29, 8, 0, 0, TimeSpan.Zero)));
Check(leapService.CreateDefaults().ExpiredAt == new DateOnly(2025, 2, 28), "Leap-day issuance ends on Feb 28");
Check(service.CalculateRenewalDate(new DateOnly(2028, 2, 29)) == new DateOnly(2029, 2, 28), "Leap-day renewal");
foreach (var field in new[] { "MemberCode", "FullName" })
{
    var member = Input(); member.GetType().GetProperty(field)!.SetValue(member, "  ");
    Check(service.ValidateInput(member).Any(e => e.MemberNames.Contains(field)), "Required " + field);
}
foreach (var (field, value) in new (string, object)[] {
    ("MemberCode", "DG !"), ("MemberCode", new string('A', 51)), ("FullName", new string('A', 201)),
    ("DateOfBirth", today.AddDays(1)), ("Email", "aa"), ("Phone", "123"), ("Phone", new string('1',16)),
    ("Gender", "Unknown"), ("MemberTypeId", 0), ("Address", new string('A',501)),
    ("Organization", new string('A',201)), ("Notes", new string('A',2001)) })
{
    var member = Input(); member.GetType().GetProperty(field)!.SetValue(member, value);
    Check(service.ValidateInput(member).Any(e => e.MemberNames.Contains(field)), "Invalid " + field);
    await Reject(() => service.AddAsync(member), "Invalid field does not reach add");
}
Check(repository.Writes == 0, "Invalid input never writes");
var normalized = Input(); normalized.MemberCode = " DG-01 "; normalized.FullName = " Nguyễn Văn An "; normalized.Email = " ";
Check(service.ValidateInput(normalized).Count == 0 && normalized.Email == null && normalized.FullName == "Nguyễn Văn An" && normalized.MemberCode == "DG-01", "Input normalization");
repository.CodeExists = true;
await Reject(() => service.AddAsync(Input()), "Duplicate card code");
repository.CodeExists = false;
((MemberTypeStub)(object)typeRepository).Exists = false;
await Reject(() => service.AddAsync(Input()), "Invalid foreign key");
((MemberTypeStub)(object)typeRepository).Exists = true;
var created = Input(); created.MemberStatus = "Closed"; created.ExpiredAt = today.AddYears(20); created.RegisteredAt = new DateTime(1990,1,1);
Check(await service.AddAsync(created) == 1, "Valid add");
Check(repository.LastMember!.MemberStatus == "Active" && repository.LastMember.ExpiredAt == today.AddYears(1) && repository.LastMember.RegisteredAt == clock.GetLocalNow().DateTime, "Creation ignores forged card metadata");
repository.Stored = new MemberDTO { MemberId = 1, MemberCode = "DG-01", FullName = "Old", MemberTypeId = 1, TypeName = "Sinh viên", MemberStatus = "Suspended", ExpiredAt = today.AddMonths(6), RegisteredAt = new DateTime(2020,1,1) };
var edited = Input(); edited.MemberId = 1; edited.MemberStatus = "Active"; edited.ExpiredAt = today.AddYears(10); edited.RegisteredAt = DateTime.Now;
await service.UpdateAsync(edited);
Check(repository.LastMember!.MemberStatus == "Suspended" && repository.LastMember.ExpiredAt == today.AddMonths(6) && repository.LastMember.RegisteredAt == new DateTime(2020,1,1), "Editing preserves status expiry and registration");
Check(repository.ExcludedId == 1, "Duplicate check excludes edited member");
var updated = repository.Updates;
await service.SetLockedAsync(1, true); Check(repository.Locked == true && repository.Updates == updated, "Lock uses dedicated method");
await service.SetLockedAsync(1, false); Check(repository.Locked == false && repository.Updates == updated, "Unlock uses dedicated method");
await service.RenewCardAsync(1); Check(repository.RenewToday == today && repository.Updates == updated, "Renew uses dedicated method and correct date");
repository.InUse = true; var deletes = repository.Deletes;
await Reject(() => service.DeleteAsync(1), "Cannot delete loan history"); Check(repository.Deletes == deletes, "Delete blocked before write");
repository.InUse = false; await service.DeleteAsync(1); Check(repository.Deletes == deletes + 1, "Unused member can be deleted");
repository.WriteResult = false;
await Reject(() => service.UpdateAsync(edited), "Failed update");
await Reject(() => service.SetLockedAsync(1,true), "Failed lock");
await Reject(() => service.RenewCardAsync(1), "Failed renewal");
await Reject(() => service.DeleteAsync(1), "Failed deletion");
repository.WriteResult = true;
foreach (var id in new[] { 0, -1 }) {
    await Reject(() => service.SetLockedAsync(id, true), "Invalid lock id");
    await Reject(() => service.RenewCardAsync(id), "Invalid renewal id");
    await Reject(() => service.DeleteAsync(id), "Invalid delete id");
}
repository.Stored = null;
await Reject(() => service.SetLockedAsync(1,true), "Missing member lock");
await Reject(() => service.RenewCardAsync(1), "Missing member renewal");
repository.Stored = new MemberDTO { MemberId = 1, TypeName = "Sinh viên", FullName = "Nguyễn Văn An", MemberStatus = "Suspended", ExpiredAt = today.AddMonths(6) };
repository.Count = 25;
var results = await service.SearchAsync(" An ", 1, "Suspended", 999, 10);
Check(results.Page == 3 && results.TotalCount == 25 && results.TotalPages == 3, "Page beyond last is clamped");
Check(repository.Search == ("An", (int?)1, "Suspended", 3, 10), "Combined name type status filters passed to database");
Check(results.Items[0].TypeName == "Sinh viên", "DTO type name is preserved");
results = await service.SearchAsync(page: -1,pageSize: 1000); Check(results.Page == 1 && results.PageSize == 100, "Paging bounds");
repository.Count = 0; results = await service.SearchAsync(page: 10); Check(results.Page == 1 && results.TotalPages == 1, "Empty search paging");
await Reject(() => service.SearchAsync(status:"Invalid"), "Unknown status");
await Reject(() => service.SearchAsync(memberTypeId:-1), "Invalid member type filter");
await Reject(() => service.SearchAsync(name:new string('a',201)), "Long search name");

MemberController Controller() {
    var controller = new MemberController(service, new MemberTypeService(typeRepository));
    controller.TempData = new TempDataDictionary(new DefaultHttpContext(), new TempDataStub());
    return controller;
}
var controller = Controller();
var invalid = Input(); invalid.Email = "aa";
Check(await controller.Create(invalid) is ViewResult && controller.ModelState.ContainsKey("Email"), "Controller returns field error");
controller = Controller();
var renew = (ViewResult)await controller.Renew(1);
Check(((MemberRenewViewModel)renew.Model!).NewExpiredAt == today.AddMonths(6).AddYears(1), "Renewal confirmation date");
Check(await controller.ChangeStatusConfirmed(1,null) is BadRequestResult, "Missing status intent cannot unlock");
Check(await controller.Edit(0, edited) is BadRequestResult, "Invalid edit route");
Check(await controller.RenewConfirmed(0) is BadRequestResult, "Invalid renewal route");
Check(await controller.DeleteConfirmed(0) is BadRequestResult, "Invalid delete route");
foreach (var action in new[] { "Create", "Edit" }) {
    var method = typeof(MemberController).GetMethods().Single(m => m.Name == action && m.GetCustomAttribute<HttpPostAttribute>() != null);
    var bind = method.GetParameters().Last().GetCustomAttribute<BindAttribute>()!;
    Check(!bind.Include.Intersect(new[]{"ExpiredAt","MemberStatus","RegisteredAt"}).Any(), action + " binding excludes card metadata");
}
foreach (var action in new[] { "ChangeStatusConfirmed", "RenewConfirmed", "DeleteConfirmed", "Create", "Edit" }) {
    var method = typeof(MemberController).GetMethods().Single(m => m.Name == action && m.GetCustomAttribute<HttpPostAttribute>() != null);
    Check(method.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() != null, action + " has anti-forgery validation");
}
// Verify DateOnly and joined TypeName materialization using Dapper's real mapper.
RuntimeHelpers.RunClassConstructor(typeof(MemberRepository).TypeHandle);
var table = new DataTable(); table.Columns.Add("MemberId", typeof(int)); table.Columns.Add("ExpiredAt", typeof(DateTime)); table.Columns.Add("DateOfBirth", typeof(DateTime)); table.Columns.Add("TypeName", typeof(string));
table.Rows.Add(1, new DateTime(2027,11,24), new DateTime(2000,1,1), "Sinh viên");
using var reader = table.CreateDataReader();
var dto = reader.Parse<MemberDTO>().Single();
Check(dto.ExpiredAt == new DateOnly(2027,11,24) && dto.DateOfBirth == new DateOnly(2000,1,1) && dto.TypeName == "Sinh viên", "SQL date and DTO mapping");

// Render the actual MVC views and exercise model binding/antiforgery over HTTP.
// Ephemeral keys and repository doubles keep these checks independent of local DB/account state.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    ApplicationName = typeof(MemberController).Assembly.GetName().Name,
    ContentRootPath = Path.GetFullPath("SLib23T1080004.WebApp")
});
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Logging.ClearProviders();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(MemberController).Assembly);
builder.Services.AddSingleton(service);
builder.Services.AddSingleton(new MemberTypeService(typeRepository));
builder.Services.AddAuthentication("Cookies").AddCookie();
builder.Services.AddAuthorization();
await using var app = builder.Build();
app.UseAuthentication();
// Member HTTP checks exercise an authenticated employee; login is covered by BookEmployeeManagementChecks.
app.Use(async (context, next) =>
{
    context.User = new SLib23T1080004.WebApp.WebUserData
    {
        UserId = "1", UserName = "employee@example.com", DisplayName = "Nhân viên kiểm thử",
        Roles = new List<string> { SLib23T1080004.WebApp.WebUserRoles.Employee }
    }.CreatePrincipal();
    await next();
});
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Member}/{action=Index}/{id?}");
await app.StartAsync();
try
{
    var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
    using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(address) };
    repository.Count = 25;
    repository.Stored.MemberTypeId = 1;
    repository.Stored.MemberCode = "DG-01";
    var response = await client.GetAsync("/Member?name=An&memberTypeId=1&status=Suspended&page=2&pageSize=10");
    var html = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    Check(response.IsSuccessStatusCode && html.Contains("Sinh viên") && html.Contains("Trang 2/3"), "HTTP renders DTO list and paging");
    Check(html.Contains("memberTypeId=1") && html.Contains("status=Suspended") && html.Contains("name=An"), "Page links retain combined filters");
    Check(html.Contains("/Member/Renew/1") && html.Contains("/Member/ChangeStatus/1"), "Dedicated card action links");
    foreach (var action in new[] { "Create", "Edit/1" })
    {
        response = await client.GetAsync("/Member/" + action);
        html = await response.Content.ReadAsStringAsync();
        Check(response.IsSuccessStatusCode && html.Contains("__RequestVerificationToken"), action + " renders with anti-forgery token");
        Check(!System.Text.RegularExpressions.Regex.IsMatch(html, @"<(input|select)[^>]*name=""(ExpiredAt|MemberStatus|RegisteredAt)"""), action + " has no editable card metadata");
    }
    response = await client.GetAsync("/Member/Renew/1");
    html = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    Check(response.IsSuccessStatusCode && html.Contains("24/05/2028") && html.Contains("Gia hạn không tự mở khóa"), "HTTP renewal preview and locked-card warning");
    response = await client.GetAsync("/Member/ChangeStatus/1?locked=false");
    html = await response.Content.ReadAsStringAsync();
    Check(response.IsSuccessStatusCode && html.Contains("name=\"locked\" value=\"false\""), "Unlock confirmation retains explicit intent");
    Check((await client.PostAsync("/Member/Renew/1", new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode == System.Net.HttpStatusCode.BadRequest, "HTTP rejects missing anti-forgery token");
    response = await client.GetAsync("/Member/Create");
    html = await response.Content.ReadAsStringAsync();
    var token = System.Text.RegularExpressions.Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
    var fields = new Dictionary<string,string> {
        ["__RequestVerificationToken"] = token, ["MemberCode"] = "DG-02", ["FullName"] = "Nguyễn Văn Bình",
        ["MemberTypeId"] = "1", ["Email"] = "aa", ["MemberStatus"] = "Closed", ["ExpiredAt"] = "2040-01-01", ["RegisteredAt"] = "1990-01-01"
    };
    response = await client.PostAsync("/Member/Create", new FormUrlEncodedContent(fields));
    html = System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    Check(response.IsSuccessStatusCode && html.Contains("Email không đúng định dạng"), "HTTP reports Vietnamese field validation");
    fields["Email"] = "binh@example.com";
    response = await client.PostAsync("/Member/Create", new FormUrlEncodedContent(fields));
    Check(response.StatusCode == System.Net.HttpStatusCode.Redirect && repository.LastMember!.ExpiredAt == today.AddYears(1) && repository.LastMember.MemberStatus == "Active", "HTTP creation ignores forged status and expiration");
    response = await client.GetAsync("/Member/Edit/1");
    html = await response.Content.ReadAsStringAsync();
    fields["__RequestVerificationToken"] = System.Text.RegularExpressions.Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
    fields["MemberId"] = "1";
    response = await client.PostAsync("/Member/Edit/1", new FormUrlEncodedContent(fields));
    Check(response.StatusCode == System.Net.HttpStatusCode.Redirect && repository.LastMember!.ExpiredAt == today.AddMonths(6) && repository.LastMember.MemberStatus == "Suspended", "HTTP edit cannot change status or expiry");
}
finally { await app.StopAsync(); }
Console.WriteLine($"Passed {passed} member management checks.");

public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
public class MemberStub : IMemberRepository
{
    public MemberDTO? Stored { get; set; }
    public Member? LastMember { get; private set; }
    public bool CodeExists { get; set; }
    public bool InUse { get; set; }
    public bool WriteResult { get; set; } = true;
    public int Count { get; set; }
    public int Writes { get; private set; }
    public int Updates { get; private set; }
    public int Deletes { get; private set; }
    public int ExcludedId { get; private set; }
    public bool? Locked { get; private set; }
    public DateOnly? RenewToday { get; private set; }
    public (string?, int?, string?, int, int) Search { get; private set; }
    public Task<int> CountAsync(string? name,int? type,string? status) => Task.FromResult(Count);
    public Task<IEnumerable<MemberDTO>> SearchAsync(string? name,int? type,string? status,int page,int size) { Search = (name,type,status,page,size); return Task.FromResult<IEnumerable<MemberDTO>>(Stored == null ? Array.Empty<MemberDTO>() : new[]{Stored}); }
    public Task<MemberDTO?> GetAsync(int id) => Task.FromResult(Stored);
    public Task<bool> MemberCodeExistsAsync(string code,int excludedId = 0) { ExcludedId=excludedId; return Task.FromResult(CodeExists); }
    public Task<int> AddAsync(Member member) { Writes++; LastMember=member; return Task.FromResult(1); }
    public Task<bool> UpdateAsync(Member member) { Writes++; Updates++; LastMember=member; return Task.FromResult(WriteResult); }
    public Task<bool> SetLockedAsync(int id,bool locked) { Writes++; Locked=locked; return Task.FromResult(WriteResult); }
    public Task<bool> RenewCardAsync(int id,DateOnly today) { Writes++; RenewToday=today; return Task.FromResult(WriteResult); }
    public Task<bool> DeleteAsync(int id) { Writes++; Deletes++; return Task.FromResult(WriteResult); }
    public Task<bool> InUsedAsync(int id) => Task.FromResult(InUse);
}
public class MemberTypeStub : DispatchProxy
{
    public bool Exists { get; set; } = true;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
    {
        "GetAsync" => Task.FromResult(Exists ? new MemberType { MemberTypeId=1, TypeName="Sinh viên", IsActive=true } : null),
        "ListAsync" => Task.FromResult<IEnumerable<MemberType>>(new[]{new MemberType {MemberTypeId=1,TypeName="Sinh viên",IsActive=true}}),
        _ => throw new NotSupportedException(method.Name)
    };
}
public class TempDataStub : ITempDataProvider
{
    public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
    public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
}
