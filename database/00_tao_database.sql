-- Tạo CSDL phát triển (chạy khi chưa có). Sau đó chạy 01_schema.sql trên CSDL AirlineBooking.
IF DB_ID(N'AirlineBooking') IS NULL
    CREATE DATABASE AirlineBooking COLLATE Vietnamese_CI_AS;
GO
