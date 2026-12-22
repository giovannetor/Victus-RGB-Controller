# Run in Windows PowerShell 5.1 as the user testing the app. No activation or device access.
$ErrorActionPreference = 'Stop'
$name = 'VictusRGB.ControllerLab'
$pkg = @(Get-AppxPackage -Name $name)
if ($pkg.Count -eq 0) { Write-Output 'Package absent for this user.'; exit 3 }
if ($pkg.Count -ne 1 -or $pkg[0].Version -ne '0.3.2.1') { throw 'Unexpected lab package version or count.' }
$p = $pkg[0]
$manifest = Get-AppxPackageManifest -Package $p.PackageFullName
$app = $manifest.Package.Applications.Application
$contract = 'com.microsoft.windows.lighting'
if ($app.Id -ne 'VictusDesktop' -or $app.Extensions.Extension.AppExtension.Name -ne $contract) {
    throw 'Lighting declaration missing.'
}
Write-Output "Installed: $name $($p.Version) | status: $($p.Status)"
Write-Output "Activation ID: $($p.PackageFamilyName)!VictusDesktop"
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$catalog = [Windows.ApplicationModel.AppExtensions.AppExtensionCatalog,Windows.ApplicationModel,ContentType=WindowsRuntime]
$op = $catalog::Open($contract).FindAllAsync()
$adapter = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetParameters().Length -eq 1 -and
    $_.GetParameters()[0].ParameterType.Name -eq ('IAsyncOperation' + [char]96 + '1')
}
$task = $adapter.MakeGenericMethod($catalog.GetMethod('FindAllAsync').ReturnType.GetGenericArguments()).Invoke($null,@($op))
if (!$task.Wait(8000)) { throw 'Catalog query timed out.' }
$found = @($task.Result | Where-Object { $_.Package.Id.FamilyName -eq $p.PackageFamilyName -and $_.Id -eq 'VictusLighting' })
Write-Output "Lighting extension visible: $($found.Count -eq 1)"
if ($found.Count -ne 1) { exit 4 }
Write-Output 'Check foreground access separately in the installed app.'
