# Local dependency gate notices

| Component | License |
| --- | --- |
| Unity Editor | Unity Editor Software Terms |
| .NET SDK | MIT |
| Python | PSF-2.0 |
| Microsoft.CodeAnalysis.CSharp | MIT |
| Microsoft.CodeAnalysis.Common | MIT |
| Microsoft.CodeAnalysis.Analyzers | MIT |

| attrs | MIT |
| jsonschema | MIT |
| jsonschema-specifications | MIT |
| referencing | MIT |
| rpds-py | MIT |
| typing-extensions | PSF-2.0 |

Unity Editor is supplied by Unity Technologies under the [Unity Editor Software Terms](https://unity.com/legal/editor-terms-of-service/software).
The [.NET SDK distribution](https://dotnet.microsoft.com/download/dotnet/10.0) includes its license and third-party notices.
Python is copyright © Python Software Foundation. See the [Python license and incorporated notices](https://docs.python.org/3.12/license.html).
Roslyn packages are copyright © Microsoft Corporation. See the [MIT license](https://licenses.nuget.org/MIT) and the package notices supplied by the [NuGet.org feed](https://api.nuget.org/v3/index.json).

Python distributions are supplied from the approved offline wheel inventory `/opt/sandspire-libs/python-wheels`:
- `attrs-26.1.0-py3-none-any.whl` — SHA-256 `c647aa4a12dfbad9333ca4e71fe62ddc36f4e63b2d260a37a8b83d2f043ac309`.
- `jsonschema-4.26.0-py3-none-any.whl` — SHA-256 `d489f15263b8d200f8387e64b4c3a75f06629559fb73deb8fdfb525f2dab50ce`.
- `jsonschema_specifications-2025.9.1-py3-none-any.whl` — SHA-256 `98802fee3a11ee76ecaca44429fda8a41bff98b00a0f2838151b113f210cc6fe`.
- `referencing-0.37.0-py3-none-any.whl` — SHA-256 `381329a9f99628c9069361716891d34ad94af76e461dcb0335825aecc7692231`.
- `rpds_py-2026.9.1-cp312-cp312-manylinux_2_17_x86_64.manylinux2014_x86_64.whl` — SHA-256 `addeda51556dac7c1a2f14cda62db8b621cd12afba3091d03a96c72932387eab`.
- `typing_extensions-4.16.0-py3-none-any.whl` — SHA-256 `481caa481374e813c1b176ada14e97f1f67a4539ce9cfeb3f350d78d6370c2e8`.

## Unity Localization packages

The Unity Package Registry supplies Localization 1.5.14, Addressables 2.11.2 and
Scriptable Build Pipeline 3.0.3 under the Unity Companion License. See each
package's LICENSE.md. Localization also bundles SmartFormat (MIT, copyright
2011–2019 axuno gGmbH, Scott Rippey, Bernhard Millauer and other contributors).
The MIT notice is supplied in Localization's Third Party Notices.md.
Addressables and Scriptable Build Pipeline enter the lock as transitive dependencies.
