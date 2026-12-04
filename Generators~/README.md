# Bộ sinh code

[← RiseOn.Transitions](../README.md)

Unity bỏ qua thư mục có dấu ~; chỉ nạp DLL ở Runtime/Generators có nhãn RoslynAnalyzer.
DLL sinh registry cho assembly tham chiếu pack và chạy analyzer kiểm tra operation.
Xem [quy tắc phân giải](../Runtime/Operations/README.md).

## Build lại

Với SDK: `dotnet build "Generators~" -c Release`.
Không có SDK có thể gọi csc.dll của Unity bằng NetCoreRuntime/dotnet.exe, dùng
-target:library, -nostdlib+, tham chiếu netstandard2.0, Microsoft.CodeAnalysis 4.3.0,
Microsoft.CodeAnalysis.CSharp 4.3.0, System.Collections.Immutable 6.0.0 và System.Memory.
Unity 6000.3.19f1 chỉ kèm facade netstandard 2.1 trong NetStandard; để xuất DLL thực sự
tham chiếu 2.0, dùng reference netstandard.library 2.0.3 trong NuGet cache.

Giữ tên assembly RiseOn.Transitions.Generators, xuất đè DLL trong Runtime/Generators.
Target netstandard2.0; tham chiếu Roslyn mới hơn 4.3.0 có thể không nạp được ở Unity.
Giữ nguyên .meta của DLL: GUID, nhãn RoslynAnalyzer, tắt mọi platform và kiểm tra
reference đều là cấu hình cần thiết cho Unity nhận nó là analyzer.