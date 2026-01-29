#AI Notes

#AI tools used
	•	ChatGPT was used as a reference and sounding board to validate the overall approach and confirm best practices.How AI was used
	1.	To validate the high-level design of a small .NET web application that:
	•	reads dates in multiple formats
	•	calls the Open-Meteo historical API
	•	caches results per date
	•	exposes aggregated results via /api/weather
	2.	To sanity-check UI requirements for a simple Razor Pages frontend with loading, error handling, and basic interactions.

AI was used similarly to documentation or peer review, not as a code generator.

Example where an AI suggestion was not ideal
	•	An initial suggestion involved using DateTime.Parse, which can behave inconsistently depending on system locale.
	•	I identified this risk and implemented the solution manually using DateTime.TryParseExact with explicit formats and CultureInfo.InvariantCulture.
	•	This ensured deterministic parsing and correct rejection of invalid dates such as April 31.

What I implemented manually (and why)
	•	Date parsing and validation logic: implemented explicitly to ensure correctness across formats and invalid inputs.
	•	API integration and error handling: written manually to handle network failures, missing data, and no-data scenarios gracefully.
	•	Local caching logic: implemented with file existence checks and fallback behavior for corrupted cache files.
	•	UI behavior and interactions: sorting, filtering, and row details were implemented manually to keep the logic simple, transparent, and easy to explain during a walkthrough.