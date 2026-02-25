using Microsoft.AspNetCore.Mvc;
using test_Api.NewFolder.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});

// ? ?? ??? Services ?? ServiceConfiguration
builder.Services.ServiceConfiguration(builder.Configuration);
builder.Services.AddSignalR();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API v1");
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");        // ? ??? Authentication
app.UseAuthentication();         // ? ??????? ??? ????
app.UseAuthorization();
app.UseStaticFiles();
app.MapControllers();
// ? ?? ???? Hub
app.Run();