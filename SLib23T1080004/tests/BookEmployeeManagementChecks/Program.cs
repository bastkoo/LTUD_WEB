using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using SLib23T1080004.WebApp;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.DTOs;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.WebApp.Controllers;

int passed=0;
void Check(bool condition,string name){if(!condition)throw new Exception("FAILED: "+name);passed++;}
async Task Reject(Func<Task> action,string name){try{await action();}catch(Exception e)when(e is ValidationException or InvalidOperationException or ArgumentOutOfRangeException){passed++;return;}throw new Exception("FAILED: "+name);}
var br=new BookStub();var er=new EmployeeStub();
var pr=ReferenceStub<Publisher>.Create<IPublisherRepository>(new Publisher{PublisherId=1,PublisherName="NXB Giáo Dục",IsActive=true});
var lr=ReferenceStub<Language>.Create<ILanguageRepository>(new Language{LanguageId=1,LanguageName="Tiếng Việt",LanguageCode="VI",IsActive=true});
var ar=ReferenceStub<Author>.Create<IAuthorRepository>(new Author{AuthorId=1,AuthorName="Nguyễn Nhật Ánh",IsActive=true});
var cr=ReferenceStub<Category>.Create<ICategoryRepository>(new Category{CategoryId=1,CategoryName="Văn học",IsActive=true});
var books=new BookService(br,pr,lr,ar,cr);var employees=new EmployeeService(er);
BookDTO Book()=>new(){Title="Sách kiểm tra",ISBN="9780306406157",PublisherId=1,LanguageId=1,AuthorIds=new[]{1},CategoryIds=new[]{1}};
Employee Employee()=>new(){FirstName="An",LastName="Nguyễn Văn",Email="an@example.com"};
Check(typeof(BookDTO).BaseType==typeof(Book)&&typeof(EmployeeDTO).BaseType==typeof(Employee),"DTO inheritance");
Check(!typeof(IBookRepository).GetInterfaces().Any()&&!typeof(IEmployeeRepository).GetInterfaces().Any(),"Repositories do not inherit common CRUD");
foreach(var(field,value)in new(string,object)[]{("Title"," "),("Title",new string('a',301)),("Subtitle",new string('a',301)),("ISBN","abc"),("ISBN","9780306406158"),("PublicationYear",(short)0),("PublicationYear",(short)(DateTime.Today.Year+1)),("PageCount",0),("PublisherId",0),("LanguageId",-1),("AuthorIds",new[]{0}),("CategoryIds",new[]{-1}),("CoverImagePath","javascript:alert(1)"),("CoverImagePath","//example.com/x"),("Description",new string('a',5001)),("Edition",new string('a',101))})
{
 var b=Book();typeof(BookDTO).GetProperty(field)!.SetValue(b,value);
 Check(books.ValidateInput(b).Any(e=>e.MemberNames.Contains(field)),"Book field "+field);
 await Reject(()=>books.AddAsync(b),"Book invalid input blocks writes");
}
var longIsbn=Book();longIsbn.ISBN=new string('-',33)+"9780306406157";Check(books.ValidateInput(longIsbn).Any(e=>e.MemberNames.Contains("ISBN")),"ISBN input length limit");
foreach(var isbn in new[]{"978-0-306-40615-7","0-306-40615-2","080442957X"}){var b=Book();b.ISBN=isbn;Check(books.ValidateInput(b).Count==0,"Valid ISBN "+isbn);}
var input=Book();input.AuthorIds=new[]{1,1};input.CategoryIds=new[]{1,1};books.ValidateInput(input);Check(input.AuthorIds.Length==1&&input.CategoryIds.Length==1,"Deduplicate relationship IDs");
input=Book();input.ISBN=null;input.PublisherId=null;input.LanguageId=null;input.PublicationYear=1800;Check(books.ValidateInput(input).Count==0,"Optional metadata and historical year");
Check(books.ValidateInput(null).Count>0&&br.Writes==0,"Null book and no invalid writes");
br.Duplicate=true;await Reject(()=>books.AddAsync(Book()),"Duplicate ISBN");br.Duplicate=false;
foreach(var field in new[]{"PublisherId","LanguageId","AuthorIds","CategoryIds"})
{
 var b=Book();typeof(BookDTO).GetProperty(field)!.SetValue(b,field.EndsWith("Ids")?new[]{99}:(object)99);
 await Reject(()=>books.AddAsync(b),"Missing foreign key "+field);
}
input=Book();input.IsActive=false;input.CreatedAt=new DateTime(1990,1,1);await books.AddAsync(input);Check(br.Saved!.IsActive&&br.Saved.CreatedAt.Date==DateTime.Today,"Book defaults are server-controlled");
br.Stored=new BookDTO{BookId=1,Title="Sách mẫu",IsActive=false,CreatedAt=new DateTime(2020,1,1),PublisherName="NXB Giáo Dục",LanguageName="Tiếng Việt",AuthorNames="Nguyễn Nhật Ánh",CategoryNames="Văn học",AuthorIds=new[]{1},CategoryIds=new[]{1},ISBN="9780306406157"};
input=Book();input.BookId=1;input.IsActive=true;input.CreatedAt=DateTime.Now;await books.UpdateAsync(input);Check(!br.Saved!.IsActive&&br.Saved.CreatedAt.Year==2020&&br.Saved.UpdatedAt.HasValue,"Book edit preserves status creation date");
var updates=br.Updates;await books.SetActiveAsync(1,true);Check(br.Active==true&&br.Updates==updates,"Dedicated book status method");
br.InUse=true;await Reject(()=>books.DeleteAsync(1),"Cannot delete book with copies");Check(br.Deletes==0,"Copies block deletion");br.InUse=false;await books.DeleteAsync(1);Check(br.Deletes==1,"Unused book deletion");
br.Count=25;var bf=new BookSearchFilterDTO{Keyword=" Sách ",PublisherId=1,LanguageId=1,AuthorId=1,CategoryId=1,IsActive=false,Page=999,PageSize=10};var found=await books.SearchAsync(bf);Check(found.Page==3&&found.TotalPages==3&&br.Filter!.Keyword=="Sách"&&br.Filter.AuthorId==1&&br.Filter.CategoryId==1&&br.Filter.IsActive==false,"Book search and last-page clamp");
await Reject(()=>books.SearchAsync(new BookSearchFilterDTO{PublisherId=-1}),"Invalid book filter");
br.WriteResult=false;await Reject(()=>books.UpdateAsync(input),"Failed book update");await Reject(()=>books.SetActiveAsync(1,true),"Failed book status");await Reject(()=>books.DeleteAsync(1),"Failed book deletion");br.WriteResult=true;
foreach(var(field,value)in new(string,object)[]{("FirstName"," "),("LastName"," "),("Email","aa"),("Email",new string('a',255)),("FirstName",new string('a',101)),("Phone","123"),("Phone",new string('1',16)),("Address",new string('a',501)),("DateOfBirth",DateOnly.FromDateTime(DateTime.Today.AddDays(1)))})
{
 var e=Employee();typeof(Employee).GetProperty(field)!.SetValue(e,value);Check(employees.ValidateInput(e).Any(x=>x.MemberNames.Contains(field)),"Employee field "+field);await Reject(()=>employees.AddAsync(e),"Employee invalid input blocks writes");
}
Check(employees.ValidateInput(null).Count>0&&er.Writes==0,"Null employee and no invalid writes");
er.Duplicate=true;await Reject(()=>employees.AddAsync(Employee()),"Duplicate email");er.Duplicate=false;
var employee=Employee();employee.IsWorking=false;employee.Password="secret123";await employees.AddAsync(employee);Check(er.Saved!.IsWorking&&er.Saved.Password!.StartsWith("PBKDF2$600000$")&&er.Saved.Password!="secret123","Employee defaults and password hash");
var parts=er.Saved!.Password!.Split('$');Check(CryptographicOperations.FixedTimeEquals(Convert.FromBase64String(parts[3]),Rfc2898DeriveBytes.Pbkdf2("secret123",Convert.FromBase64String(parts[2]),600000,HashAlgorithmName.SHA256,32)),"Hash verifies against password");
er.Stored=new EmployeeDTO{EmployeeId=1,FirstName="An",LastName="Nguyễn Văn",Email="an@example.com",IsWorking=false};
employee=Employee();employee.EmployeeId=1;employee.IsWorking=true;employee.Password="forged";await employees.UpdateAsync(employee);Check(!er.Saved!.IsWorking&&er.Saved.Password==null,"Employee profile edit does not change status or password");
updates=er.Updates;await employees.SetWorkingAsync(1,true);Check(er.Working==true&&er.Updates==updates,"Dedicated work status method");
await Reject(()=>employees.ChangePasswordAsync(1,"short","short"),"Short password");await Reject(()=>employees.ChangePasswordAsync(1,"new-secret","different"),"Password confirmation");
await employees.ChangePasswordAsync(1,"new-secret","new-secret");Check(er.Hash!.StartsWith("PBKDF2$600000$")&&er.Updates==updates,"Dedicated password method");
er.InUse=true;await Reject(()=>employees.DeleteAsync(1),"Cannot delete employee with loans");Check(er.Deletes==0,"Loan history blocks employee deletion");er.InUse=false;await employees.DeleteAsync(1);Check(er.Deletes==1,"Unused employee deletion");
er.Count=25;var staff=await employees.SearchAsync(" An ",false,999,10);Check(staff.Page==3&&er.Search==("An",(bool?)false,3,10),"Employee search filters and paging");
er.WriteResult=false;await Reject(()=>employees.UpdateAsync(employee),"Failed employee update");await Reject(()=>employees.SetWorkingAsync(1,true),"Failed working status");await Reject(()=>employees.DeleteAsync(1),"Failed employee deletion");er.WriteResult=true;
foreach(var id in new[]{0,-1}){await Reject(()=>books.SetActiveAsync(id,true),"Invalid book status id");await Reject(()=>employees.SetWorkingAsync(id,true),"Invalid employee status id");}

// Authentication checks use the same password format as the employee service.
er.LoginEmployee = new Employee { EmployeeId=1, FirstName="An", LastName="Nguyễn Văn", Email="an@example.com", IsWorking=true, Role=0, Password=er.Hash };
Check((await employees.AuthenticateAsync(" an@example.com ","new-secret")) is {Role:0, Password:null},"Authenticate from repository without exposing password");
Check(await employees.AuthenticateAsync("an@example.com","wrong")==null,"Wrong password denied");
Check(await employees.AuthenticateAsync("missing@example.com","new-secret")==null,"Unknown email denied");
er.LoginEmployee.IsWorking=false;Check(await employees.AuthenticateAsync("an@example.com","new-secret")==null,"Inactive account denied");er.LoginEmployee.IsWorking=true;
er.LoginEmployee.Role=2;Check(await employees.AuthenticateAsync("an@example.com","new-secret")==null,"Unknown role denied");er.LoginEmployee.Role=0;
var originalHash=er.LoginEmployee.Password;er.LoginEmployee.Password="PBKDF2$600000$bad$hash";Check(await employees.AuthenticateAsync("an@example.com","new-secret")==null,"Malformed hash denied");er.LoginEmployee.Password=originalHash;
er.LoginEmployee.Password="legacy-secret";
var loginWrites=er.Writes;
Check(await employees.AuthenticateAsync("an@example.com","wrong")==null&&er.Writes==loginWrites,"Wrong legacy password does not migrate");
Check((await employees.AuthenticateAsync("an@example.com","legacy-secret"))?.Role==0&&er.Hash!.StartsWith("PBKDF2$600000$")&&er.Writes==loginWrites+1,"Legacy password authenticates and migrates to PBKDF2");
er.LoginEmployee.Password=er.Hash;
Check((await employees.AuthenticateAsync("an@example.com","legacy-secret"))?.Role==0&&er.Writes==loginWrites+1,"Migrated password authenticates without another write");
er.LoginEmployee.Password="legacy-secret";er.WriteResult=false;
Check(await employees.AuthenticateAsync("an@example.com","legacy-secret")==null,"Failed password migration denies login");
er.WriteResult=true;er.LoginEmployee.Password=originalHash;
Check(typeof(HomeController).GetCustomAttribute<AuthorizeAttribute>() is {Roles:null},"Home allows every authenticated role");
foreach(var controller in typeof(BookController).Assembly.GetTypes().Where(t=>t.IsSubclassOf(typeof(Microsoft.AspNetCore.Mvc.Controller))&&t!=typeof(AccountController)&&t!=typeof(HomeController)))
 Check(controller.GetCustomAttribute<AuthorizeAttribute>()?.Roles==WebUserRoles.Employee,"Employee authorization on "+controller.Name);

// Use the real MVC pipeline and compiled Razor views with test repositories.
var builder=WebApplication.CreateBuilder(new WebApplicationOptions{ApplicationName=typeof(BookController).Assembly.GetName().Name,ContentRootPath=Path.GetFullPath("SLib23T1080004.WebApp")});
builder.WebHost.UseUrls("http://127.0.0.1:0");builder.Logging.ClearProviders();builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddControllersWithViews().AddApplicationPart(typeof(BookController).Assembly);
builder.Services.AddSingleton(books);builder.Services.AddSingleton(employees);builder.Services.AddSingleton(new PublisherService(pr));builder.Services.AddSingleton(new LanguageService(lr));builder.Services.AddSingleton(new AuthorService(ar));builder.Services.AddSingleton(new CategoryService(cr));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{o.LoginPath="/Account/Login";o.AccessDeniedPath="/Account/AccessDenied";});
builder.Services.AddAuthorization();
await using var app=builder.Build();app.UseAuthentication();app.UseAuthorization();app.MapControllerRoute("default","{controller=Book}/{action=Index}/{id?}");await app.StartAsync();
try
{
 var url=app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
 using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){BaseAddress=new Uri(url)};
 async Task<string> Get(string path){var response=await client.GetAsync(path);var html=await response.Content.ReadAsStringAsync();Check(response.IsSuccessStatusCode,"HTTP "+path);return System.Net.WebUtility.HtmlDecode(html);}
 string Token(string html)=>Regex.Match(html,@"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
 Check((await client.GetAsync("/Book")).Headers.Location?.OriginalString.Contains("/Account/Login")==true,"Anonymous redirected to login");
 var loginHtml=await Get("/Account/Login");
 Check((await client.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>{{"username","an@example.com"},{"password","new-secret"}}))).StatusCode==System.Net.HttpStatusCode.BadRequest,"Login requires CSRF token");
 async Task<HttpResponseMessage> Login(string password,string returnUrl="") {
  var page=await Get("/Account/Login");
  return await client.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",Token(page)},{"username","an@example.com"},{"password",password},{"returnUrl",returnUrl}}));
 }
 var loginResponse=await Login("wrong");Check(!loginResponse.Headers.Contains("Set-Cookie"),"Failed login issues no authentication cookie");
 foreach(var blockedRole in new[]{2,-1})
 {
  er.LoginEmployee.Role=blockedRole;
  var writesBeforeLogin=er.Writes;
  loginResponse=await Login("new-secret");
  var rejectedHtml=System.Net.WebUtility.HtmlDecode(await loginResponse.Content.ReadAsStringAsync());
  Check(loginResponse.IsSuccessStatusCode&&loginResponse.Headers.Location==null&&rejectedHtml.Contains("tài khoản không được phép đăng nhập"),"Non-employee remains on login page: "+blockedRole);
  Check(!loginResponse.Headers.Contains("Set-Cookie")&&er.Writes==writesBeforeLogin,"Non-employee gets no cookie or password update: "+blockedRole);
  Check((await client.GetAsync("/Book")).Headers.Location?.OriginalString.Contains("/Account/Login")==true,"Non-employee remains unauthenticated: "+blockedRole);
 }
 er.LoginEmployee.Role=1;loginResponse=await Login("new-secret");
 Check(loginResponse.Headers.Location?.OriginalString=="/Home"&&loginResponse.Headers.Contains("Set-Cookie"),"Manager receives cookie and redirects home");
 var managerHome=await Get("/Home");Check(managerHome.Contains("Quản lý"),"Manager can open home with correct role");
 foreach(var protectedPath in new[]{"/Book","/Employee","/Member","/Publisher","/Borrowing","/Returns"})
  Check((await client.GetAsync(protectedPath)).Headers.Location?.OriginalString.Contains("/Account/AccessDenied")==true,"Manager denied employee page "+protectedPath);
 var denied=await client.GetAsync("/Account/AccessDenied");Check(denied.StatusCode==System.Net.HttpStatusCode.Forbidden,"Denied page returns 403");
 Check((await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",Token(managerHome)}}))).StatusCode==System.Net.HttpStatusCode.Redirect,"Manager can log out from home");
 er.LoginEmployee.Role=0;loginResponse=await Login("new-secret","https://example.com");Check(loginResponse.Headers.Location?.OriginalString=="/Home","External return URL ignored");
 var html=await Get("/Book?keyword=Sách&publisherId=1&languageId=1&authorId=1&categoryId=1&isActive=false&page=2&pageSize=10");
 Check(html.Contains("Nguyễn Nhật Ánh")&&html.Contains("Văn học")&&html.Contains("Trang 2/3")&&html.Contains("publisherId=1")&&html.Contains("isActive=false"),"Book DTO and filtered pagination rendered");
 html=await Get("/Employee?keyword=An&isWorking=false&page=2&pageSize=10");Check(html.Contains("Nguyễn Văn An")&&html.Contains("Trang 2/3")&&html.Contains("isWorking=false"),"Employee DTO and pagination rendered");
 foreach(var entity in new[]{"Book","Employee"})foreach(var action in new[]{"Create","Edit/1"})
 {
  html=await Get($"/{entity}/{action}");Check(Token(html).Length>0&&!Regex.IsMatch(html,@"<(input|select)[^>]*name=""(IsActive|IsWorking|CreatedAt|UpdatedAt)"""),"Forms exclude protected metadata");
  if(entity=="Book")Check(html.Contains("name=\"AuthorIds\"")&&html.Contains("name=\"CategoryIds\""),"Book links can be edited");
  if(entity=="Employee"&&action.StartsWith("Edit"))Check(!html.Contains("name=\"Password\""),"Profile edit has no password field");
 }
 html=await Get("/Book/Details/1");Check(html.Contains("Nguyễn Nhật Ánh")&&html.Contains("Văn học"),"Book detail uses DTO");
 await Get("/Employee/Details/1");await Get("/Book/Delete/1");await Get("/Employee/Delete/1");
 html=await Get("/Book/ChangeStatus/1?active=true");Check(html.Contains("name=\"active\" value=\"true\""),"Book status confirmation");
 html=await Get("/Employee/ChangeStatus/1?working=true");Check(html.Contains("name=\"working\" value=\"true\""),"Employee status confirmation");
 Check((await client.PostAsync("/Book/ChangeStatus/1",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode==System.Net.HttpStatusCode.BadRequest,"Book status requires anti-forgery");
 html=await Get("/Book/Edit/1");var data=new Dictionary<string,string>{{"__RequestVerificationToken",Token(html)},{"BookId","1"},{"Title","Sách kiểm tra"},{"ISBN","9780306406157"},{"PublisherId","1"},{"LanguageId","1"},{"AuthorIds","1"},{"CategoryIds","1"},{"IsActive","true"},{"CreatedAt","1990-01-01"}};
 var response=await client.PostAsync("/Book/Edit/1",new FormUrlEncodedContent(data));Check(response.StatusCode==System.Net.HttpStatusCode.Redirect&&!br.Saved!.IsActive&&br.Saved.CreatedAt.Year==2020&&br.Saved.AuthorIds.SequenceEqual(new[]{1}),"HTTP book edit protects metadata and saves relationships");
 data["ISBN"]="invalid";response=await client.PostAsync("/Book/Edit/1",new FormUrlEncodedContent(data));html=System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());Check(response.IsSuccessStatusCode&&html.Contains("ISBN phải là ISBN-10")&&html.Contains("Nguyễn Nhật Ánh"),"Invalid ISBN returns Vietnamese errors and choices");
 html=await Get("/Employee/Edit/1");data=new(){{"__RequestVerificationToken",Token(html)},{"EmployeeId","1"},{"FirstName","An"},{"LastName","Nguyễn Văn"},{"Email","an@example.com"},{"IsWorking","true"},{"Password","forged-password"}};
 response=await client.PostAsync("/Employee/Edit/1",new FormUrlEncodedContent(data));Check(response.StatusCode==System.Net.HttpStatusCode.Redirect&&!er.Saved!.IsWorking&&er.Saved.Password==null,"HTTP employee edit protects work status and password");
 html=await Get("/Employee/ChangePassword/1");data=new(){{"__RequestVerificationToken",Token(html)},{"EmployeeId","1"},{"Password","short"},{"ConfirmPassword","short"}};
 response=await client.PostAsync("/Employee/ChangePassword/1",new FormUrlEncodedContent(data));html=System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());Check(response.IsSuccessStatusCode&&html.Contains("Mật khẩu phải từ 8 đến 128")&&!html.Contains("value=\"short\""),"Password errors are retained and password values cleared");
 data["Password"]="long-secret";data["ConfirmPassword"]="different";response=await client.PostAsync("/Employee/ChangePassword/1",new FormUrlEncodedContent(data));html=System.Net.WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());Check(html.Contains("Mật khẩu xác nhận không khớp"),"Password mismatch error");
 data["ConfirmPassword"]="long-secret";response=await client.PostAsync("/Employee/ChangePassword/1",new FormUrlEncodedContent(data));Check(response.StatusCode==System.Net.HttpStatusCode.Redirect&&er.Hash!.StartsWith("PBKDF2$600000$"),"HTTP password change uses dedicated hashed write");
 var headerHtml=await Get("/Book");Check(headerHtml.Contains("Nguyễn Văn An")&&headerHtml.Contains("an@example.com"),"Header displays logged-in employee");
 Check((await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode==System.Net.HttpStatusCode.BadRequest,"Logout requires CSRF token");
 Check((await client.GetAsync("/Book/ChangeStatus/1")).StatusCode==System.Net.HttpStatusCode.BadRequest&&(await client.GetAsync("/Employee/ChangeStatus/1")).StatusCode==System.Net.HttpStatusCode.BadRequest,"Missing intent cannot change statuses");
 var logoutPage=await Get("/Book");
 Check((await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>{{"__RequestVerificationToken",Token(logoutPage)}}))).StatusCode==System.Net.HttpStatusCode.Redirect,"Logout redirects");
 Check((await client.GetAsync("/Book")).Headers.Location?.OriginalString.Contains("/Account/Login")==true,"Logout removes authenticated access");
 er.LoginEmployee.Password="new-secret";
 loginResponse=await Login("new-secret");
 Check(loginResponse.StatusCode==System.Net.HttpStatusCode.Redirect&&loginResponse.Headers.Contains("Set-Cookie"),"Legacy login issues authentication cookie");
 Check((await client.GetAsync("/Book")).IsSuccessStatusCode,"Legacy employee cookie grants protected access");
}
finally{await app.StopAsync();}
Console.WriteLine($"Passed {passed} book and employee management checks.");

public class BookStub:IBookRepository
{
 public BookDTO? Stored{get;set;} public BookDTO? Saved{get;private set;} public bool Duplicate{get;set;} public bool InUse{get;set;} public bool WriteResult{get;set;}=true;public int Count{get;set;}public int Writes{get;private set;}public int Updates{get;private set;}public int Deletes{get;private set;}public bool? Active{get;private set;}public BookSearchFilterDTO? Filter{get;private set;}
 public Task<int> CountAsync(BookSearchFilterDTO f)=>Task.FromResult(Count);
 public Task<IEnumerable<BookDTO>> SearchAsync(BookSearchFilterDTO f){Filter=f;return Task.FromResult<IEnumerable<BookDTO>>(Stored==null?Array.Empty<BookDTO>():new[]{Stored});}
 public Task<BookDTO?> GetAsync(int id)=>Task.FromResult(Stored);
 public Task<bool> IsbnExistsAsync(string isbn,int excludedId=0)=>Task.FromResult(Duplicate);
 public Task<int> AddAsync(BookDTO b){Writes++;Saved=b;return Task.FromResult(1);}
 public Task<bool> UpdateAsync(BookDTO b){Writes++;Updates++;Saved=b;return Task.FromResult(WriteResult);}
 public Task<bool> SetActiveAsync(int id,bool active){Writes++;Active=active;return Task.FromResult(WriteResult);}
 public Task<bool> InUsedAsync(int id)=>Task.FromResult(InUse);
 public Task<bool> DeleteAsync(int id){Writes++;Deletes++;return Task.FromResult(WriteResult);}
}
public class EmployeeStub:IEmployeeRepository
{
 public Employee? LoginEmployee;
 public Task<Employee?> FindByEmailAsync(string email)=>Task.FromResult(LoginEmployee?.Email == email ? LoginEmployee : null);
 public EmployeeDTO? Stored{get;set;} public Employee? Saved{get;private set;} public bool Duplicate{get;set;}public bool InUse{get;set;}public bool WriteResult{get;set;}=true;public int Count{get;set;}public int Writes{get;private set;}public int Updates{get;private set;}public int Deletes{get;private set;}public bool? Working{get;private set;}public string? Hash{get;private set;}public(string?,bool?,int,int)Search{get;private set;}
 public Task<int> CountAsync(string? k,bool? w)=>Task.FromResult(Count);
 public Task<IEnumerable<EmployeeDTO>> SearchAsync(string? k,bool? w,int p,int s){Search=(k,w,p,s);return Task.FromResult<IEnumerable<EmployeeDTO>>(Stored==null?Array.Empty<EmployeeDTO>():new[]{Stored});}
 public Task<EmployeeDTO?> GetAsync(int id)=>Task.FromResult(Stored);
 public Task<bool> EmailExistsAsync(string email,int excludedId=0)=>Task.FromResult(Duplicate);
 public Task<int> AddAsync(Employee e){Writes++;Saved=e;return Task.FromResult(1);}
 public Task<bool> UpdateAsync(Employee e){Writes++;Updates++;Saved=e;return Task.FromResult(WriteResult);}
 public Task<bool> SetWorkingAsync(int id,bool w){Writes++;Working=w;return Task.FromResult(WriteResult);}
 public Task<bool> ChangePasswordAsync(int id,string hash){Writes++;Hash=hash;return Task.FromResult(WriteResult);}
 public Task<bool> InUsedAsync(int id)=>Task.FromResult(InUse);
 public Task<bool> DeleteAsync(int id){Writes++;Deletes++;return Task.FromResult(WriteResult);}
}
public class ReferenceStub<T>:DispatchProxy where T:class
{
 public T Item{get;set;}=null!;
 public static R Create<R>(T item)where R:class{var proxy=DispatchProxy.Create<R,ReferenceStub<T>>();((ReferenceStub<T>)(object)proxy).Item=item;return proxy;}
 protected override object? Invoke(MethodInfo? method,object?[]? args)=>method!.Name switch{"ListAsync"=>Task.FromResult<IEnumerable<T>>(new[]{Item}),"GetAsync"=>Task.FromResult((int)args![0]! == 1?Item:null),_=>throw new NotSupportedException(method.Name)};
}
