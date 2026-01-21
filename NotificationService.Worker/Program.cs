using NotificationService.Domain.Interfaces;
using NotificationService.Infrastructure.Email;
using NotificationService.Infrastructure.Messaging;
using NotificationService.Infrastructure.RabbitMq;
using NotificationService.Infrastructure.Sms;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHostedService<SmsConsumer>();
builder.Services.AddHostedService<EmailConsumer>();

builder.Services.AddSingleton<ISmsSender, TwilioSmsSender>();
builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<IEmailService, SendGridEmailSender>();
builder.Services.AddHostedService<AuthEmailConsumer>();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
