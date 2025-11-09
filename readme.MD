# Create project MVC
```sh
dotnet new mvc
```

# Create DB final_exam_2025
```sql
CREATE DATABASE final_exam_2025
    DEFAULT CHARACTER SET = 'utf8mb4';
```

# Install packages:
```sh
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet add package Microsoft.EntityFrameworkCore.Tools
dotnet add package Microsoft.VisualStudio.Web.CodeGeneration.Design
dotnet add package MySql.EntityFrameworkCore
```
Remove method OnConfigureModel in FinalExam2025Context.cs
Then, edit `Program.cs`:
```cs
builder.Services.AddDbContext<FinalExam2025Context>(options =>
{
    options.UseMySQL(builder.Configuration.GetConnectionString("DefaultConnection")??throw new Exception("Fail to connect DB"));
});
```

# Configure DB connection
Edit file appsettings.json:
```json
{
    ...
    "ConnectionStrings": {
        "DefaultConnection": "Server=localhost;Uid=root;Pwd=Step@2025;port=3388;database=final_exam_2025"
    }
}
```

# Add Identity package
```sh
dotnet add package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add package Microsoft.AspNetCore.Identity.UI
```

## Update Db context:
Inherits from `IdentityDbContext<IdentityUser>` instead.

# Update Program.cs:
```cs
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
}).AddEntityFrameworkStores<FinalExam2025Context>();
//...after UseRouting();
app.UseAuthentication();
app.UseAuthorization();
```

## Add migrations and run it
```sh
dotnet ef migrations add "Add Identity"
dotnet ef database update
```

## Generate UI files
```sh
dotnet aspnet-codegenerator identity -dc StudentAttendanceSystem.Data.FinalExam2025Context 
```

