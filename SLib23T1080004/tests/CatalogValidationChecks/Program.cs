using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using SLib23T1080004.BussinesLayer;
using SLib23T1080004.DataLayer.Interfaces;
using SLib23T1080004.Models.Entities;
using SLib23T1080004.WebApp.Controllers;

// Run with: dotnet run --project tests/CatalogValidationChecks
var publisherRepo = RepositoryStub<Publisher>.Create<IPublisherRepository>();
var authorRepo = RepositoryStub<Author>.Create<IAuthorRepository>();
var categoryRepo = RepositoryStub<Category>.Create<ICategoryRepository>();
var languageRepo = RepositoryStub<Language>.Create<ILanguageRepository>();
var memberTypeRepo = RepositoryStub<MemberType>.Create<IMemberTypeRepository>();
var locationRepo = RepositoryStub<Location>.Create<ILocationRepository>();
var publisherService = new PublisherService(publisherRepo);
var authorService = new AuthorService(authorRepo);
var categoryService = new CategoryService(categoryRepo);
var languageService = new LanguageService(languageRepo);
var memberTypeService = new MemberTypeService(memberTypeRepo);
var locationService = new LocationService(locationRepo);

int passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception($"FAILED: {name}");
    passed++;
}
async Task Reject(Func<Task> action, string name)
{
    try { await action(); }
    catch (ValidationException) { passed++; return; }
    throw new Exception($"FAILED: {name}");
}
IReadOnlyList<ValidationResult> Validate(object? model) => model switch
{
    Publisher value => publisherService.ValidateInput(value),
    Author value => authorService.ValidateInput(value),
    Category value => categoryService.ValidateInput(value),
    Language value => languageService.ValidateInput(value),
    MemberType value => memberTypeService.ValidateInput(value),
    Location value => locationService.ValidateInput(value),
    null => authorService.ValidateInput(null),
    _ => throw new ArgumentException("Unsupported input")
};
bool HasError(object? model, string field) => Validate(model).Any(e => e.MemberNames.Contains(field));

Check(HasError(null, ""), "Null input");
Check(HasError(new Publisher { PublisherName = "  " }, "PublisherName"), "Whitespace name");
Check(HasError(new Publisher { PublisherName = "NXB", Email = "bad" }, "Email"), "Invalid email");
Check(HasError(new Publisher { PublisherName = "NXB", Phone = "abc" }, "Phone"), "Invalid phone");
foreach (var url in new[] { "javascript:alert(1)", "ftp://example.com", "relative/path" })
    Check(HasError(new Publisher { PublisherName = "NXB", Website = url }, "Website"), "Unsafe or invalid URL");
var publisher = new Publisher { PublisherName = " NXB ", Email = " contact@example.com ", Website = " https://example.com ", Address = "  " };
Check(Validate(publisher).Count == 0 && publisher.PublisherName == "NXB" && publisher.Email == "contact@example.com" && publisher.Address == null, "Normalize publisher");
Check(HasError(new Author { AuthorName = "A", BirthDate = new DateOnly(2000, 1, 1), DeathDate = new DateOnly(1999, 1, 1) }, "DeathDate"), "Date order");
Check(HasError(new Author { AuthorName = "A", BirthDate = DateOnly.FromDateTime(DateTime.Today).AddDays(1) }, "BirthDate"), "Future birth date");
var today = DateOnly.FromDateTime(DateTime.Today);
Check(HasError(new Author { AuthorName = "A", DeathDate = today.AddDays(1) }, "DeathDate"), "Future death date");
Check(HasError(new Author { AuthorName = "A", BirthDate = today, DeathDate = today }, "DeathDate"), "Death date must be strictly after birth date");
Check(Validate(new Author { AuthorName = "Nguyễn Nhật Ánh", BirthDate = today.AddDays(-1), DeathDate = today }).Count == 0, "Dates one day apart, in same year, are valid");
Check(Validate(new Author { AuthorName = "A" }).Count == 0, "Unknown dates are optional");
foreach (var phone in new[] { "123", "1234567890123456", "1234+5678", "phone1234567" })
    Check(HasError(new Publisher { PublisherName = "P", Phone = phone }, "Phone"), "Invalid phone number length or characters");
Check(Validate(new Publisher { PublisherName = "P", Phone = "+84 912 345 678" }).Count == 0, "Formatted international phone");
foreach (var code in new[] { "V", "VI EN", "VI!", "123" })
    Check(HasError(new Language { LanguageName = "L", LanguageCode = code }, "LanguageCode"), "Language code syntax");
Check(Validate(new Language { LanguageName = "English", LanguageCode = "en-US" }).Count == 0, "Language code with region");
Check(HasError(new Location { LocationName = "L", LocationCode = "A 1!" }, "LocationCode"), "Location code syntax");
Check(Validate(new Location { LocationName = "Kệ sách", LocationCode = "T2-P1_K03", Floor = "Tầng 2", Room = "Phòng 201", Shelf = "Kệ A" }).Count == 0, "Named location parts are valid");
Check(HasError(new Author { AuthorName = "A\u0000B" }, "AuthorName"), "Control characters in single line input");
Check(Validate(new Author { AuthorName = "A", Biography = "Dòng 1\nDòng 2\tGhi chú" }).Count == 0, "Multiline biography");
var textLimits = new (object Model, string Field, int Limit)[]
{
    (new Author { AuthorName = "A" }, "AuthorName", 200),
    (new Author { AuthorName = "A" }, "Biography", 5000),
    (new Publisher { PublisherName = "P" }, "PublisherName", 200),
    (new Publisher { PublisherName = "P" }, "Address", 500),
    (new Publisher { PublisherName = "P" }, "Phone", 30),
    (new Publisher { PublisherName = "P" }, "Email", 254),
    (new Publisher { PublisherName = "P" }, "Website", 2048),
    (new Category { CategoryName = "C" }, "CategoryName", 100),
    (new Category { CategoryName = "C" }, "Description", 2000),
    (new Language { LanguageName = "L", LanguageCode = "EN" }, "LanguageName", 100),
    (new MemberType { TypeName = "M" }, "TypeName", 100),
    (new Location { LocationName = "L", LocationCode = "A1" }, "LocationCode", 50),
    (new Location { LocationName = "L", LocationCode = "A1" }, "LocationName", 200),
    (new Location { LocationName = "L", LocationCode = "A1" }, "Floor", 50),
    (new Location { LocationName = "L", LocationCode = "A1" }, "Room", 50),
    (new Location { LocationName = "L", LocationCode = "A1" }, "Shelf", 50),
    (new Location { LocationName = "L", LocationCode = "A1" }, "Description", 2000)
};
foreach (var (model, field, limit) in textLimits)
{
    model.GetType().GetProperty(field)!.SetValue(model, new string('a', limit + 1));
    Check(HasError(model, field), $"{model.GetType().Name}.{field}: over limit");
}
Check(HasError(new Category { CategoryName = "C", ParentCategoryId = 0 }, "ParentCategoryId"), "Invalid parent ID");
Check(HasError(new Category { CategoryId = 1, CategoryName = "C", ParentCategoryId = 1 }, "ParentCategoryId"), "Self parent");
Check(HasError(new Language { LanguageName = "L", LanguageCode = " " }, "LanguageCode"), "Required language code");
Check(HasError(new Language { LanguageName = "L", LanguageCode = new string('a', 11) }, "LanguageCode"), "Language code length");
Check(HasError(new Location { LocationName = "L", LocationCode = " " }, "LocationCode"), "Required location code");
foreach (var value in new[] { 0, 51 })
    Check(HasError(new MemberType { TypeName = "M", MaxActiveLoans = value }, "MaxActiveLoans"), "Loan count limits");
foreach (var value in new[] { 0, 366 })
    Check(HasError(new MemberType { TypeName = "M", LoanPeriodDays = value }, "LoanPeriodDays"), "Loan period limits");
foreach (var value in new[] { -1, 11 })
    Check(HasError(new MemberType { TypeName = "M", MaxRenewals = value }, "MaxRenewals"), "Renewal limits");
Check(Validate(new MemberType { TypeName = "M", MaxActiveLoans = 50, LoanPeriodDays = 365, MaxRenewals = 10 }).Count == 0, "Valid upper limits");

// Repositories record writes so rejected input must never reach persistence.
await Reject(() => publisherService.AddAsync(new Publisher { PublisherName = "P", Email = "bad" }), "Service rejects email");
await Reject(() => authorService.UpdateAsync(new Author { AuthorId = 1, AuthorName = " " }), "Service rejects empty author");
await Reject(() => authorService.AddAsync(new Author { AuthorName = "A", BirthDate = today, DeathDate = today }), "Service add rejects equal dates");
await Reject(() => authorService.UpdateAsync(new Author { AuthorId = 1, AuthorName = "A", BirthDate = today, DeathDate = today }), "Service update rejects equal dates");
await Reject(() => publisherService.AddAsync(new Publisher { PublisherName = "P", Phone = "123" }), "Service rejects short phone");
await Reject(() => languageService.AddAsync(new Language { LanguageName = "L", LanguageCode = "A!" }), "Service rejects code syntax");
await Reject(() => locationService.AddAsync(new Location { LocationName = "L", LocationCode = "A B" }), "Service rejects location code syntax");
await Reject(() => categoryService.AddAsync(new Category { CategoryName = "C", ParentCategoryId = 9 }), "Missing parent");
var categoryState = (RepositoryStub<Category>)(object)categoryRepo;
categoryState.Items.AddRange(new[] { new Category { CategoryId = 2, ParentCategoryId = 3 }, new Category { CategoryId = 3, ParentCategoryId = 1 } });
await Reject(() => categoryService.UpdateAsync(new Category { CategoryId = 1, CategoryName = "C", ParentCategoryId = 2 }), "Descendant parent cycle");
((RepositoryStub<Language>)(object)languageRepo).Items.Add(new Language { LanguageId = 1, LanguageCode = "VI" });
await Reject(() => languageService.AddAsync(new Language { LanguageName = "Vietnamese", LanguageCode = " vi " }), "Duplicate language code");
await Reject(() => languageService.AddAsync(new Language { LanguageId = 1, LanguageName = "Vietnamese", LanguageCode = "VI" }), "Create cannot bypass duplicate check with supplied ID");
((RepositoryStub<Location>)(object)locationRepo).Items.Add(new Location { LocationId = 1, LocationCode = "A1" });
await Reject(() => locationService.AddAsync(new Location { LocationName = "Shelf", LocationCode = " a1 " }), "Duplicate location code");
await Reject(() => locationService.AddAsync(new Location { LocationId = 1, LocationName = "Shelf", LocationCode = "A1" }), "Create location cannot bypass duplicate check with supplied ID");
await Reject(() => memberTypeService.AddAsync(new MemberType { TypeName = "M", LoanPeriodDays = -1 }), "Service rejects negative loan days");

var controllers = new (Controller Controller, object Model)[]
{
    (new PublisherController(publisherService), new Publisher { PublisherName = " " }),
    (new AuthorController(authorService), new Author { AuthorName = " " }),
    (new AuthorController(authorService), new Author { AuthorName = "A", BirthDate = today, DeathDate = today }),
    (new AuthorController(authorService), new Author { AuthorName = "A", BirthDate = today.AddDays(1) }),
    (new CategoriesController(categoryService), new Category { CategoryName = " " }),
    (new LanguageController(languageService), new Language { LanguageName = "L", LanguageCode = " " }),
    (new MemberTypeController(memberTypeService), new MemberType { TypeName = "M", MaxRenewals = -1 }),
    (new LocationController(locationService), new Location { LocationName = "L", LocationCode = " " })
};
foreach (var (controller, model) in controllers)
{
    var type = controller.GetType();
    Check(type.GetMethod("Details") == null, $"{type.Name}: details removed");
    var result = await (Task<IActionResult>)type.GetMethod("Create", new[] { model.GetType() })!.Invoke(controller, new[] { model })!;
    Check(result is ViewResult && !controller.ModelState.IsValid, $"{type.Name}: input errors return form");
    Check(await (Task<IActionResult>)type.GetMethod("DeleteConfirmed")!.Invoke(controller, new object[] { 0 })! is BadRequestResult, $"{type.Name}: invalid delete ID");
    var edit = type.GetMethod("Edit", new[] { typeof(int), model.GetType() })!;
    Check(await (Task<IActionResult>)edit.Invoke(controller, new object[] { 0, model })! is BadRequestResult, $"{type.Name}: invalid edit ID");
    model.GetType().GetProperty(model.GetType().Name + "Id")!.SetValue(model, 1);
    controller.ModelState.Clear();
    var editResult = await (Task<IActionResult>)edit.Invoke(controller, new object[] { 1, model })!;
    Check(editResult is ViewResult && !controller.ModelState.IsValid, $"{type.Name}: invalid edit data returns form");
    if (controller is CategoriesController)
        Check(controller.ViewBag.ParentCategories != null, "Category dropdown retained after input error");
}
foreach (var repo in new object[] { publisherRepo, authorRepo, categoryRepo, languageRepo, memberTypeRepo, locationRepo })
    Check((int)repo.GetType().GetProperty("Writes")!.GetValue(repo)! == 0, "Rejected input did not write data");

// Editing a code without changing it is valid; changed rows must be reported truthfully.
Check(await languageService.UpdateAsync(new Language { LanguageId = 1, LanguageName = "Vietnamese", LanguageCode = " VI " }), "Unchanged code can be saved");
var publisherState = (RepositoryStub<Publisher>)(object)publisherRepo;
publisherState.Items.Add(new Publisher { PublisherId = 1, PublisherName = "P" });
publisherState.WriteResult = false;
try
{
    await publisherService.UpdateAsync(new Publisher { PublisherId = 1, PublisherName = "P" });
    throw new Exception("FAILED: failed update was reported successful");
}
catch (InvalidOperationException) { passed++; }
Console.WriteLine($"Passed {passed} catalog validation checks.");

public class RepositoryStub<T> : DispatchProxy where T : class
{
    public List<T> Items { get; } = new();
    public int Writes { get; private set; }
    public bool WriteResult { get; set; } = true;
    public static TRepository Create<TRepository>() where TRepository : class => DispatchProxy.Create<TRepository, RepositoryStub<T>>();
    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        switch (method!.Name)
        {
            case "ListAsync": return Task.FromResult<IEnumerable<T>>(Items);
            case "GetAsync":
                var idProperty = typeof(T).GetProperty(typeof(T).Name + "Id")!;
                return Task.FromResult(Items.FirstOrDefault(item => (int)idProperty.GetValue(item)! == (int)args![0]!));
            case "InUsedAsync": return Task.FromResult(false);
            case "AddAsync": Writes++; return Task.FromResult(1);
            case "UpdateAsync":
            case "DeleteAsync": Writes++; return Task.FromResult(WriteResult);
            default: throw new NotSupportedException(method.Name);
        }
    }
}
