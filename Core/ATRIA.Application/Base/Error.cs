namespace ATRIA.Application.Base;

// Tek bir hata. PropertyName: hatanın ait olduğu form alanı ("EndDate"). Genel hatalarda boş.
// ZenBlog'da get/set'li bir class'tı; burada record: bir kez oluşturulur, sonra değiştirilemez.
// Bir hatanın mesajı oluşturulduktan sonra değişmemeli; record bunu garanti eder.
// JSON'a yine { "propertyName": "...", "errorMessage": "..." } olarak çıkar, Angular tarafı ZenBlog'daki gibi kalır.
public sealed record Error(string PropertyName, string ErrorMessage);