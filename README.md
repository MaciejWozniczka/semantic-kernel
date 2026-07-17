# semantic-kernel

To repozytorium zawiera kilka prostych przykładów pokazujących, jak można rozmawiać z modelem AI i łączyć go z dodatkowymi funkcjami, takimi jak pobieranie danych czy obsługa obrazów.

## Projekty konsolowe

### `semantic-kernel-console-chat`

To najprostszy przykład rozmowy z AI w oknie konsoli. Użytkownik wpisuje wiadomość, a aplikacja zwraca odpowiedź. Ten projekt pokazuje podstawowy scenariusz zwykłego czatu tekstowego. Model przyjmuje tutaj rolę kreatywnego bajkopisarza.

### `semantic-kernel-console-multimodal`

To przykład rozmowy z AI, w której oprócz tekstu można wykorzystywać także obrazy. Projekt pokazuje scenariusz, w którym model analizuje więcej niż samą wiadomość tekstową i może uwzględnić również zawartość zdjęcia lub grafiki. Ten projekt służy do analizy zdjęć ruchu ulicznego oraz określania natężenia ruchu oraz sprawności kamery.

## Projekty webowe

Ta część repozytorium pokazuje prostą aplikację webową do rozmowy z AI oraz pomocnicze elementy, które dostarczają jej dane. Całość działa jako jeden zestaw projektów webowych.

### `semantic-kernel-web-chat`

To webowy interfejs czatu. Użytkownik rozmawia tutaj z AI w przeglądarce, zamiast w konsoli. Aplikacja może korzystać z dodatkowych funkcji, na przykład sprawdzania daty, godziny albo kursu waluty.

### `semantic-kernel-web-customer-api`

To proste API z przykładową listą klientów. Nie jest to osobna aplikacja dla użytkownika końcowego, tylko źródło danych, z którego może korzystać część webowa. Dzięki temu AI może odwoływać się do informacji o klientach.

### `semantic-kernel-web-host`

To projekt, który spina webowe elementy w jedną całość. Pilnuje, żeby aplikacja czatu i API klientów działały razem jako jeden zestaw. To właśnie tutaj znajduje się integracja z Aspire Dashboard, który pozwala obserwować uruchomione elementy części webowej w jednym miejscu.

### `semantic-kernel-web-services`

To projekt techniczny przygotowany pod wspólne usługi dla części webowej. W obecnej postaci nie pokazuje osobnej funkcji dla użytkownika, ale stanowi miejsce na współdzielone elementy zaplecza.
