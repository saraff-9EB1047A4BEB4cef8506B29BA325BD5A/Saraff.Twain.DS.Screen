using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Saraff.Twain.DS.Screen.ComponentModel;
using Extensions = Saraff.Twain.DS.Extensions;
using IoC = Saraff.Twain.DS.IoC;

// Управление общими сведениями о сборке осуществляется с помощью 
// набора атрибутов. Измените значения этих атрибутов, чтобы изменить сведения,
// связанные со сборкой.
[assembly: AssemblyTitle("Saraff.Twain.DS.Screen")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("SARAFF SOFTWARE")]
[assembly: AssemblyProduct("Saraff Screen DS")]
[assembly: AssemblyCopyright("Copyright © SARAFF SOFTWARE 2016")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Параметр ComVisible со значением FALSE делает типы в сборке невидимыми 
// для COM-компонентов.  Если требуется обратиться к типу в этой сборке через 
// COM, задайте атрибуту ComVisible значение TRUE для этого типа.
[assembly: ComVisible(false)]

// Следующий GUID служит для идентификации библиотеки типов, если этот проект будет видимым для COM
[assembly: Guid("86b9e482-0046-4151-b4b7-bc95391eab94")]

// Сведения о версии сборки состоят из следующих четырех значений:
//
//      Основной номер версии
//      Дополнительный номер версии 
//   Номер сборки
//      Редакция
//
// Можно задать все значения или принять номера сборки и редакции по умолчанию 
// используя "*", как показано ниже:
// [assembly: AssemblyVersion("1.0.*")]
[assembly: AssemblyVersion("2.0.5.0")]
[assembly: AssemblyFileVersion("2.0.5.0")]

[assembly: DataSource(
    typeof(Saraff.Twain.DS.Screen.ScreenDataSource),
    Country = TwCountry.BELARUS,
    Language = TwLanguage.RUSSIAN,
    MaxConnectionCount = 64)]

[assembly: IoC.BindService(typeof(IScreenService), typeof(Saraff.Twain.DS.Screen.Core._ScreenService))]
[assembly: IoC.BindService(typeof(Extensions.ILog), typeof(Saraff.Twain.DS.Screen.Core._LogService))]

[assembly: InternalsVisibleTo("Saraff.Twain.DS.Screen.Tests")]
