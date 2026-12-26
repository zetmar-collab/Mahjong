# Changelog

## Mahjong Solitaire 2.0.0 • Windows x64

Wybierz **Profile i zapisy** w menu. Profil Domowy korzysta z dotychczasowych plików. Każdy nowy profil ma oddzielne ustawienia, historię, automatyczny zapis i pięć ręcznych zapisów. Po uruchomieniu gra otwiera profil Domowy. Wznawianie miejsca zapisu nie usuwa jego zawartości.

- **Nowa gra → Edytor plansz** pozwala zaznaczyć od 2 do 96 pól na jednej warstwie. Układ wymaga parzystej liczby płytek i potwierdzonego rozwiązania. Profil przechowuje do 64 projektów. Kod MJ1 obejmuje geometrię nowych układów.
- **Rodzinnie** zachowuje tryb klasyczny. Rywalizacja daje 10 punktów za parę, dodatkowe 2 za samodzielny ruch, po 1 za każdą nowo uwolnioną płytkę (do 5) i 3 za ruch w ciągu 10 sekund. Od trzeciej kolejnej samodzielnej pary gracz otrzymuje 3 punkty za serię. Podpowiedź lub tasowanie wyłącza premię w tej turze. Oddanie kolejki przerywa serię. Turniej ma 3 lub 5 rund ze zmianą pierwszego gracza. Kliknij Następna runda na ekranie zwycięstwa.
- **Ustawienia** oferują podpowiedzi zwykłe, strategiczne i eksperckie. Ekspert próbuje znaleźć pełne rozwiązanie. Po przekroczeniu budżetu wyszukiwania pojawia się oznaczona sugestia strategiczna. Zen dotyczy nowych rozgrywek solo poza wyzwaniami. Zegar i rekordy są wtedy wyłączone. Opcjonalnie włącz szum deszczu i początkowe powiększenie 150%.
- **Kalendarz** otwiera dzisiejsze i wcześniejsze wyzwania. Medale przysługują za 7, 15 i wszystkie dni miesiąca. **Statystyki** pokazują ukończone partie, odznaki i wyniki rodzinne. W starszych danych znamy tylko zakończone gry.
- **Zapisane wyniki** pozwalają przenieść starszą połowę historii do osobnego pliku w katalogu History profilu i otwierać archiwa do odczytu. Statystyki obejmują aktywną historię. Archiwizacja rozpoczyna nowy okres obliczania skuteczności.
- **Kopia zapasowa** obejmuje aktywny profil z pięcioma miejscami zapisu, bez pozostałych profili i wcześniejszych archiwów. Wykonaj kopię przed pierwszym użyciem 2.0. Wersja 2.0 czyta zapisy 1.x. Starsze aplikacje nie obsłużą nowych zapisów v2. ZIP i instalacja korzystają ze wspólnego katalogu danych.
- Lokalna wersja bez certyfikatu pozwala sprawdzać dostępność aktualizacji. Wymaga ręcznej instalacji. W wydaniu z przypisanym certyfikatem instalator przechodzi weryfikację SHA-256, podpisu Windows i certyfikatu wydawcy.



## 1.3.0 — 2026-11-15

- Aktualizacje z publicznych wydań GitHuba: sprawdzanie przy starcie i co sześć godzin, powiadomienie bez przerywania gry oraz ręczne sprawdzanie w ustawieniach. Pobieranie i instalacja wymagają decyzji gracza; instalator jest sprawdzany sumą SHA-256, a postęp zapisywany przed zamknięciem gry.
- Dwa nowe układy po 144 płytki: Cytadela (6 warstw) i Pagoda (8 warstw), z walidacją podparcia i pełnymi rozwiązaniami.
- Tryb rodzinny 2–4 graczy na jednym komputerze: imiona, kolejka, 10 punktów za parę, przekazanie kolejki, remisy, zapis i wznawianie punktacji oraz rodzinne wyniki w historii. Jedna para kończy turę; cofanie jest wyłączone.
- Drugi komplet tradycyjny: jadeitowe wykończenie, porcelanowe płytki i odrębne rysunki kół oraz bambusów. Zasady dopasowania pozostają klasyczne.
- Pasek postępu, krótkie potwierdzenie udanej pary, nowe akcje menu i formularz rodzinnego stołu. Wszystkie teksty PL/EN; ograniczenie animacji obejmuje nowe efekty.
- Generator indeksuje zależności geometrii przed szukaniem rozwiązania. Widok ponownie wykorzystuje listę legalnych par, zamrożone pędzle i ścieżki symboli. Test porównuje ścieżki seedów z algorytmem 1.2.2.

## 1.2.2 — 2026-11-12

- Naprawiono pozostającą na planszy nakładkę „Ładowanie nowej planszy…” po uruchomieniu nowej gry. Plansza odświeża się po zakończeniu ładowania i ponownie przyjmuje kliknięcia.
- Dodano testy WPF usunięcia nakładki, trafiania wskaźnikiem w płytkę i wyboru przez przycisk dla sześciu układów, ponownej gry, wyzwania dnia, kodu partii i przetasowania.

## 1.2.1 — 2026-11-07

- Ujednolicony wygląd formularzy, list, suwaków, rozwijanych sekcji i pasków przewijania we wszystkich motywach.
- Nowa hierarchia menu, karty ustawień, opisane filtry wyników i stale widoczne przyciski nowej gry.
- Poprawiony kontrast jasnego motywu, osobna obwódka fokusu bez przesuwania treści i nazwy przycisków zoomu.
- Usunięto przezroczyste brzegi proceduralnego tła lasu.
- Własne logo w wysokiej rozdzielczości, ikona pełnego ekranu rysowana wektorowo i uporządkowane statystyki gry.
- 521 kontroli WPF, w tym pomiary kontrastu i układ okna 1000 × 680; 31 zestawów testów silnika.

## 1.2.0 — 2026-11-07

- Naprawiono wszystkie siedem usterek potwierdzonych w audycie: zakres czasu, ochronę zapisu przed drugą instancją, skróty w polu nazwy, subskrypcje widoków, czas ponad dobę, budżet solvera i datę ukończenia.
- Cofanie par (również Ctrl+Z), z zapisem historii ruchów. Czas i pomoc pozostają naliczone; nie można cofać przez przetasowanie ani po zwycięstwie.
- Automatyczny zapis zwycięstwa, późniejsze jednorazowe uzupełnienie nazwy i stała data ukończenia.
- Filtrowana, wirtualizowana historia oraz rekordy osobno dla układu, zestawu i kategorii pomocy.
- Eksport/import kopii danych z sumami SHA-256, walidacją archiwum, obrazu i JSON oraz zachowaniem poprzednich plików.
- Powiększanie planszy 100–300%, przewijanie, trzy interaktywne ćwiczenia PL/EN, wyzwanie dnia offline i kody całego początkowego rozkładu MJ1.
- Limity plików danych, uporządkowany zapis w tle, odświeżanie samego zaznaczenia, ograniczony log diagnostyczny i testy WPF w CI.
- Zachowano odczyt zapisów i wyników wersji 1.1; nie wykonano migracji danych gracza.

## 1.1.0 — 2026-10-28

- Ręczne zapisywanie wyników ukończonych partii, opcjonalna nazwa gracza i lokalna historia bez duplikatów.
- Własne tło z PNG, JPEG, BMP, GIF lub TIFF, kopiowane do danych aplikacji i zachowane po ponownym uruchomieniu.
- Komunikat „Gratulacje!” z konfetti respektującym ograniczenie animacji.
- Własna ikona EXE i okna w siedmiu rozmiarach.
- Testy trwałości wyników, poprawności importu i zachowania stanu po błędzie obrazu.

## 1.0.0 — 2026-10-28

- Offline Mahjong Solitaire dla Windows x64, C# / WPF / .NET 10.
- Sześć geometrii, trzy zestawy, gwarantowane rozwiązania startowe.
- Jedno transakcyjne przetasowanie, podpowiedzi, zapis i wznowienie.
- PL / EN, trzy motywy, pięć teł, lokalne efekty dźwiękowe.
- Testy silnika oraz zintegrowane testy aplikacji WPF.
