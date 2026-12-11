# Catálogo de Juegos (C# WPF + MySQL)

Aplicación de escritorio desarrollada en **C# y WPF** con conexión a **MySQL** para gestionar el acceso de usuarios y consultar/administrar un catálogo de videojuegos.

## Características principales

* **Autenticación de usuarios:** inicio de sesión y registro con validación de credenciales contra base de datos MySQL.
* **Catálogo de videojuegos:** visualización, alta, edición, consulta y eliminación de registros de juegos.
* **Búsqueda y filtrado:** localización rápida de títulos por nombre, plataforma, género o criterios definidos en la interfaz.
* **Interfaz de escritorio WPF:** diseño estructurado en XAML con separación entre vista y lógica de acceso a datos.

## Estructura del proyecto

```text
Ignacio_Practica1/
├── Views/ o Ventanas XAML     # Ventanas de login, registro y catálogo principal
├── Models/ o Entidades C#      # Clases de usuario y videojuego
├── Data/ o Conexión MySQL      # Gestión de conexión, comandos SQL y consultas
├── App.xaml(.cs)               # Punto de entrada y recursos globales de la aplicación
└── README.md
